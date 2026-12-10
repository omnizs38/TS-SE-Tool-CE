/*
   Copyright 2016-2020 LIPtoH <liptoh.codebase@gmail.com>

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/
using System;
using System.Collections.Generic;

namespace TS_SE_Tool
{
    class TrailerDefinition
    {
        public string DefName { get; set; }
        public int CargoType { get; set; } = 0;
        public int UnitsCount { get; set; } = 1;
        public int Volume { get; set; } = 1;
        public int CargoWeight { get; set; } = 1;


        public TrailerDefinition (string _DefName)
        {
            DefName = _DefName;
        }

        public TrailerDefinition(string _DefName, int _CargoType, string _UnitsCount)
        {
            DefName = _DefName;
            CargoType = _CargoType;
            UnitsCount = int.Parse(_UnitsCount);
        }

        public TrailerDefinition(string _DefName, int _CargoType, int _UnitsCount)
        {
            DefName = _DefName;
            CargoType = _CargoType;
            UnitsCount = _UnitsCount;
        }
        /*
        public TrailerDefinition(string _DefName, int _Volume, int _CargoWeight)
        {
            DefName = _DefName;
            Volume = _Volume;
            CargoWeight = _CargoWeight;
        }
        */
    }
}
