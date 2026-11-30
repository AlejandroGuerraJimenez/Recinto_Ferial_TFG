namespace Fairground.Core.Attractions
{
    /// <summary>
    /// Booth mode. A booth starts on easy, and the panel on the right of the stage
    /// flips it to hard and back. None is the wheel, which has no mode.
    /// </summary>
    public enum AttractionDifficulty
    {
        None = 0,
        Easy = 1,
        Medium = 2,
        Hard = 3,
    }
}
