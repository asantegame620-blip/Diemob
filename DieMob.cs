using System.Text.Json;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace DieMob;

[ApiVersion(2, 1)]
public class DieMobPlugin : TerrariaPlugin
{
    public override string Name => "DieMob Lite";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Custom TShock 6";
    public override string Description => "Elimina mobs hostiles en regiones protegidas.";

    private static readonly string ConfigPath = Path.Combine(TShock.SavePath, "diemob.json");
    private HashSet<string> _regionesActivas = new(StringComparer.OrdinalIgnoreCase);
    private int _tickCounter = 0;

    public DieMobPlugin(Main game) : base(game) { }

    public override void Initialize()
    {
        CargarConfig();
        ServerApi.Hooks.GameUpdate.Register(this, OnGameUpdate);
        Commands.ChatCommands.Add(new Command("diemob.admin", CmdDieMob, "diemob"));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) ServerApi.Hooks.GameUpdate.Deregister(this, OnGameUpdate);
        base.Dispose(disposing);
    }

    private void OnGameUpdate(EventArgs args)
    {
        if (++_tickCounter < 15) return;
        _tickCounter = 0;
        if (_regionesActivas.Count == 0) return;

        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!npc.active || npc.friendly || npc.townNPC || npc.CountsAsACritter || npc.boss)
                continue;

            int tileX = (int)(npc.Center.X / 16f);
            int tileY = (int)(npc.Center.Y / 16f);

            foreach (var reg in TShock.Regions.InAreaRegion(tileX, tileY))
            {
                if (_regionesActivas.Contains(reg.Name))
                {
                    npc.active = false;
                    npc.type = 0;
                    NetMessage.SendData((int)PacketTypes.NpcUpdate, -1, -1, null, i);
                    break;
                }
            }
        }
    }

    private void CmdDieMob(CommandArgs args)
    {
        if (args.Parameters.Count < 2)
        {
            args.Player.SendErrorMessage("Uso: /diemob <add|del> <nombre_region>");
            return;
        }

        string accion = args.Parameters[0].ToLower();
        string nombre = args.Parameters[1];

        if (accion == "add")
        {
            if (TShock.Regions.GetRegionByName(nombre) == null)
            {
                args.Player.SendErrorMessage($"La región '{nombre}' no existe.");
                return;
            }
            _regionesActivas.Add(nombre);
            GuardarConfig();
            args.Player.SendSuccessMessage($"Mobs bloqueados en '{nombre}'.");
        }
        else if (accion == "del")
        {
            if (_regionesActivas.Remove(nombre))
            {
                GuardarConfig();
                args.Player.SendSuccessMessage($"Bloqueo quitado de '{nombre}'.");
            }
            else
            {
                args.Player.SendErrorMessage($"La región '{nombre}' no estaba en la lista.");
            }
        }
    }

    private void CargarConfig()
    {
        if (File.Exists(ConfigPath))
        {
            var lista = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(ConfigPath));
            if (lista != null) _regionesActivas = new HashSet<string>(lista, StringComparer.OrdinalIgnoreCase);
        }
    }

    private void GuardarConfig()
    {
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(_regionesActivas));
    }
}
