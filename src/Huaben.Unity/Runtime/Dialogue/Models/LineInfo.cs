namespace Huaben.Unity.Dialogue.Models
{
    public sealed class LineInfo
    {
        public long Uid { get; internal set; }
        public string Id { get; internal set; }
        
        public long? CharacterUid { get; internal set; }
        
        public LineDisplayType DisplayType { get; internal set; }
        public LineFlowType FlowType { get; internal set; }
        public bool Once { get; internal set; }
        
        public string VisibleIf { get; internal set; }
        public string EnabledIf { get; internal set; }
        
        public string Text { get; internal set; }
    }
}
