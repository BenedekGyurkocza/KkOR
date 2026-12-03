using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace KkOR.Data
{
    public class Map<T> : Dictionary<string, T>
    {
        public MapType MapType { get; }
        
        public Map(MapType mapType) : base(StringComparer.OrdinalIgnoreCase)
        {
            MapType = mapType;
        }
    }
}
