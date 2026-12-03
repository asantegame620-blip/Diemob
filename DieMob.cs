using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.DB;

namespace DieMob6
{
    [ApiVersion(2, 1)]
    public class DieMobPlugin : TerrariaPlugin
    {
        public override string Name => "DieMob6";
        public override string Author => "Custom";
        public override string Description => "Elimina mobs dentro de regiones especificas";
        public override Version Version => new Version(1, 0, 0);

        private string ConfigPath => Path.Combine(TShock.SavePath, "diemob_regions.json");
        private HashSet<string> ProtectedRegions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public DieMobPlugin(Main game) : base(game) { }

        public override void Initialize()
        {
            LoadRegions();
            ServerApi.Hooks.GameUpdate.Register(this, OnUpdate);
            Commands.ChatCommands.Add(new Command("diemob.admin", DieMobCmd, "diemob"));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.GameUpdate.Deregister(this, OnUpdate);
            }
            base.Dispose(disposing);
        }

        private void OnUpdate(EventArgs args)
        {
            if (ProtectedRegions.Count == 0) return;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc == null || !npc.active || npc.friendly || npc.townNPC) continue;

                int tileX = (int)(npc.position.X / 16f);
                int tileY = (int)(npc.position.Y / 16f);

                foreach (string regName in ProtectedRegions)
                {
                    Region region = TShock.Regions.GetRegionByName(regName);
                    if (region != null && region.InArea(tileX, tileY))
                    {
                        npc.active = false;
                        npc.type = 0;
                        NetMessage.SendData((int)PacketTypes.NpcUpdate, -1, -1, null, i);
                        break;
                    }
                }
            }
        }

        private void DieMobCmd(CommandArgs args)
        {
            if (args.Parameters.Count < 2)
            {
                args.Player.SendErrorMessage("Uso: /diemob <add|del> <nombre_region>");
                return;
            }

            string action = args.Parameters[0].ToLower();
            string regName = string.Join(" ", args.Parameters.Skip(1));

            if (action == "add")
            {
                if (TShock.Regions.GetRegionByName(regName) == null)
                {
                    args.Player.SendErrorMessage($"La region '{regName}' no existe.");
                    return;
                }
                ProtectedRegions.Add(regName);
                SaveRegions();
                args.Player.SendSuccessMessage($"Mobs bloqueados en la region '{regName}'.");
            }
            else if (action == "del")
            {
                if (ProtectedRegions.Remove(regName))
                {
                    SaveRegions();
                    args.Player.SendSuccessMessage($"Bloqueo quitado de '{regName}'.");
                }
                else
                {
                    args.Player.SendErrorMessage($"La region '{regName}' no estaba en la lista.");
                }
            }
        }

        private void LoadRegions()
        {
            if (File.Exists(ConfigPath))
            {
                var list = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(ConfigPath));
                if (list != null) ProtectedRegions = new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
            }
        }

        private void SaveRegions()
        {
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(ProtectedRegions.ToList()));
        }
    }
}
