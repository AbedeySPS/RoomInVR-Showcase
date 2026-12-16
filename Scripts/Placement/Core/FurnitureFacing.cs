namespace RoomInVR.Placement
{
    /// <summary>
    /// Which way the furniture models look. The Furniture Mega Pack models have their front on -Z.
    /// Used wherever the front matters (start rotation when placing, preview icons).
    /// </summary>
    public static class FurnitureFacing
    {
        /// <summary>Yaw (degrees) from the model's +Z axis to its front.</summary>
        public const float FrontYaw = 180f;
    }
}
