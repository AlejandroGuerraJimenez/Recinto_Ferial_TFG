namespace Fairground.Core.Attractions
{
    /// <summary>
    /// Chosen on the world map before entering. None means the pointer is on the model
    /// but not on a difficulty button yet.
    /// </summary>
    public enum AttractionDifficulty
    {
        None = 0,
        Easy = 1,
        Medium = 2,
        Hard = 3,
    }
}
