namespace Huaben.Unity.Dialogue.Models
{
    public sealed class CharacterInfo
    {
        public long Uid { get; internal set; }
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        public string Portrait { get; internal set; }
        public string Color { get; internal set; }
        public CharacterType Type { get; internal set; }
    }
}
