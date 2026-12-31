namespace Fairground.Core.Attractions
{
    /// <summary>
    /// One named place on the London ride. The label sits at <see cref="AnchorHeightMeters"/>.
    /// The reading text is a separate card beside the rider.
    /// </summary>
    public sealed class LondonLandmark
    {
        public LondonLandmark(
            string id,
            string name,
            double latitude,
            double longitude,
            double anchorHeightMeters,
            string reading,
            string photoResource,
            string photoCredit)
        {
            Id = id;
            Name = name;
            Latitude = latitude;
            Longitude = longitude;
            AnchorHeightMeters = anchorHeightMeters;
            Reading = reading;
            PhotoResource = photoResource;
            PhotoCredit = photoCredit;
        }

        public string Id { get; }
        public string Name { get; }
        public double Latitude { get; }
        public double Longitude { get; }
        public double AnchorHeightMeters { get; }
        public string Reading { get; }
        public string PhotoResource { get; }
        public string PhotoCredit { get; }
    }

    public static class LondonLandmarks
    {
        /// <summary>OpenStreetMap centre of the Palace of Westminster.</summary>
        public static readonly LondonLandmark Westminster = new LondonLandmark(
            "westminster",
            "Palacio de Westminster",
            51.499479,
            -0.124809,
            55.0,
            "Sede del Parlamento del Reino Unido, en la orilla norte del Támesis. " +
            "La torre del reloj queda al norte del palacio.",
            "Landmarks/westminster",
            "Foto: Colin · CC BY-SA 4.0");

        /// <summary>
        /// One reach of the Thames, the water between Westminster Bridge and the London Eye.
        /// Not the whole river.
        /// </summary>
        public static readonly LondonLandmark ThamesReach = new LondonLandmark(
            "thames-westminster",
            "Támesis",
            51.50085,
            -0.12140,
            15.0,
            "Tramo del Támesis entre el puente de Westminster y el London Eye. " +
            "El agua corre de oeste a este hacia el puente.",
            "Landmarks/thames-westminster",
            "Foto: Domob · CC BY-SA 4.0");

        public static readonly LondonLandmark[] Prototype =
        {
            Westminster,
            ThamesReach,
        };
    }
}
