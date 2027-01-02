using System;
using System.Collections.Generic;
using System.Linq;

namespace Data.Models
{
    public class OrbSpawnConfig
    {
        public IReadOnlyCollection<OrbSpawnParameters> OrbSpawnParameters { get; }

        public OrbSpawnConfig(params OrbSpawnParameters[] orbSpawnParameters)
        {
            var parameters = orbSpawnParameters ?? Array.Empty<OrbSpawnParameters>();
            OrbSpawnParameters = Array.AsReadOnly(parameters.OrderBy(parameter => parameter?.Chance).ToArray());
        }
    }
}
