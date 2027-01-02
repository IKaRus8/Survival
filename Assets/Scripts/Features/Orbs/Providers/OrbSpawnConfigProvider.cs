using Data.Interfaces;
using Data.Interfaces.Constants;
using Data.Models;
using Logic.Interfaces.Providers.Level;
using UnityEngine;

namespace Logic.Providers.Level
{
    public class OrbSpawnConfigProvider : IOrbSpawnConfigProvider
    {
        public OrbSpawnConfig Config { get; }

        public OrbSpawnConfigProvider(IGameSettings gameSettings)
        {
            var source = gameSettings.OrbSpawnConfig;
            if (source == null)
            {
                Debug.LogWarning("[Orbs] Настройки выпадения сфер отсутствуют.");
                Config = new OrbSpawnConfig();
                return;
            }

            OrbSpawnParameters heal = null;
            var repeated = false;
            foreach (var parameter in source.OrbSpawnParameters)
            {
                var id = parameter?.Id;
                if (string.IsNullOrWhiteSpace(id))
                {
                    Debug.LogWarning("[Orbs] Пустой ID сферы в настройках выпадения.");
                    continue;
                }

                if (id != Constants.Orbs.HealOrb)
                {
                    Debug.LogWarning($"[Orbs] Неизвестный ID сферы '{id}' в настройках выпадения.");
                    continue;
                }

                if (heal == null)
                {
                    heal = parameter;
                }
                else if (!repeated)
                {
                    Debug.LogWarning($"[Orbs] Повторный ID сферы '{id}' в настройках выпадения.");
                    repeated = true;
                }
            }

            if (heal == null || repeated)
            {
                Config = new OrbSpawnConfig();
                return;
            }

            if (heal.Chance >= 0f && heal.Chance <= 1f)
            {
                Config = new OrbSpawnConfig(heal);
                return;
            }

            Debug.LogWarning($"[Orbs] Шанс выпадения сферы '{heal.Id}' должен быть от 0 до 1.");
            Config = new OrbSpawnConfig();
        }
    }
}
