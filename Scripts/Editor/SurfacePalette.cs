namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// The paint colors: muted, slightly chalky interior tones in the style of classic paint makers,
    /// with our own names. Grouped by color family (the tabs in the room menu, in this order),
    /// each group sorted from light to dark. Edit freely and run "Generate Surface Catalog" again.
    /// </summary>
    public static class SurfacePalette
    {
        public static readonly (string name, string group, string hex)[] Colors =
        {
            ("Kalkweiß", "Weiß & Beige", "#F1EEE6"),
            ("Kreide", "Weiß & Beige", "#E3E1D8"),
            ("Elfenbein", "Weiß & Beige", "#EEE6D0"),
            ("Leinen", "Weiß & Beige", "#E6DFCC"),
            ("Sandstein", "Weiß & Beige", "#CBBDA3"),

            ("Vanille", "Gelb & Ocker", "#EFE3C2"),
            ("Strohgelb", "Gelb & Ocker", "#E3CF94"),
            ("Senf", "Gelb & Ocker", "#C9A54B"),
            ("Ocker", "Gelb & Ocker", "#A9803F"),

            ("Pfirsich", "Rot & Rosa", "#E3C3A8"),
            ("Altrosa", "Rot & Rosa", "#D4B0A8"),
            ("Terrakotta", "Rot & Rosa", "#B5735A"),
            ("Ziegelrot", "Rot & Rosa", "#8F5245"),

            ("Pistazie", "Grün", "#C2C8A8"),
            ("Salbei", "Grün", "#A8B29A"),
            ("Olivgrün", "Grün", "#7F8261"),
            ("Moos", "Grün", "#5E6A53"),
            ("Tannengrün", "Grün", "#334A40"),

            ("Nebelblau", "Blau", "#BDC7C9"),
            ("Taubenblau", "Blau", "#9EADB8"),
            ("Rauchblau", "Blau", "#6B7F8E"),
            ("Tintenblau", "Blau", "#2E3D4F"),

            ("Kiesel", "Grau & Braun", "#B8B0A0"),
            ("Lehm", "Grau & Braun", "#B39A80"),
            ("Taupe", "Grau & Braun", "#998C7D"),
            ("Schiefer", "Grau & Braun", "#545A5C"),
            ("Mokka", "Grau & Braun", "#54453B"),
            ("Anthrazit", "Grau & Braun", "#383B3D"),
        };
    }
}
