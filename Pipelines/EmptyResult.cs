namespace Pipelines
{
    /// <summary>
    /// Represents an empty result value for handlers that execute without returning a response.
    /// </summary>
    public struct EmptyResult
    {
        /// <summary>
        /// Gets the singleton empty result instance.
        /// </summary>
        public static readonly EmptyResult Value = new EmptyResult();
    }
}