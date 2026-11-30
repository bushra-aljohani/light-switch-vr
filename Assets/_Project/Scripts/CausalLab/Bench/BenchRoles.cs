namespace LightSwitch
{
    /// <summary>
    /// The four possible jobs of a cell group, in a fixed order that says nothing about which letter has which job.
    /// Used by the story intro (role cards) and by the evidence board (the learner's note about each group).
    /// </summary>
    public static class BenchRoles
    {
        public static readonly string[] Names = { "Hearing", "Fear memory", "Freeze command", "Walking" };
        public static readonly string[] Jobs = { "hears the tone", "links the tone to danger", "tells the body to freeze", "not about fear" };
        public static readonly string[] Letters = { "A", "B", "C", "D" };
    }
}
