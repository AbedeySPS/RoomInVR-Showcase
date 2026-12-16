using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// German display names for the Furniture Mega Pack, e.g. folder "Beds" -> "Betten",
    /// prefab "Bed07" -> "Bett", "CabinetB06" -> "Oberschrank B". The variant number is left out;
    /// the menu tells variants apart by preview image and size. Unknown names fall back to a readable English name.
    /// </summary>
    public static class GermanFurnitureNames
    {
        static readonly Dictionary<string, string> Categories = new()
        {
            ["Bathroom"] = "Bad",
            ["Beds"] = "Betten",
            ["Chairs"] = "Stühle",
            ["Closets"] = "Schränke",
            ["Drawers"] = "Kommoden",
            ["Kitchen"] = "Küche",
            ["Sofas"] = "Sofas",
            ["Tables"] = "Tische",
        };

        static readonly Dictionary<string, string> Types = new()
        {
            ["BathTub"] = "Badewanne",
            ["BathroomVanity"] = "Waschtisch",
            ["ShowerSystem"] = "Dusche",
            ["TissueHanger"] = "Papierhalter",
            ["Toilet"] = "Toilette",
            ["TowelHanger"] = "Handtuchhalter",
            ["WashBasin"] = "Waschbecken",
            ["Bed"] = "Bett",
            ["Chair"] = "Stuhl",
            ["Closet"] = "Kleiderschrank",
            ["Drawer"] = "Kommode",
            ["GasStove"] = "Gasherd",
            ["KitchenExhaust"] = "Dunstabzug",
            ["KitchenOven"] = "Backofen",
            ["MicrowaveOven"] = "Mikrowelle",
            ["Refrigerator"] = "Kühlschrank",
            ["Sink"] = "Spüle",
            ["Sofa"] = "Sofa",
            ["Table"] = "Tisch",
        };

        // Kitchen cabinets come in styles A-G: "CabinetA03", "CabinetACorner01", "CabinetA_Sink".
        static readonly Regex Cabinet = new(@"^Cabinet(?<style>[A-Z])(?<kind>Corner|_Sink)?\d*$");
        static readonly Regex TypeAndNumber = new(@"^(?<type>.*?)(?<number>\d*)$");

        public static string Category(string folderName) =>
            Categories.TryGetValue(folderName, out var german) ? german : folderName;

        public static string Item(string prefabName, FurnitureMount mount)
        {
            var cabinet = Cabinet.Match(prefabName);
            if (cabinet.Success) return KitchenCabinet(cabinet, mount);

            string type = TypeAndNumber.Match(prefabName).Groups["type"].Value;
            if (Types.TryGetValue(type, out var german)) return german;

            // "SomethingNew" -> "Something New"
            return Regex.Replace(type, "(?<=[a-z])(?=[A-Z])", " ").Replace('_', ' ').Trim();
        }

        static string KitchenCabinet(Match cabinet, FurnitureMount mount)
        {
            string style = cabinet.Groups["style"].Value;
            return cabinet.Groups["kind"].Value switch
            {
                "Corner" => $"Eckschrank {style}",
                "_Sink" => $"Spülenschrank {style}",
                _ => mount == FurnitureMount.Wall ? $"Oberschrank {style}" : $"Unterschrank {style}",
            };
        }
    }
}
