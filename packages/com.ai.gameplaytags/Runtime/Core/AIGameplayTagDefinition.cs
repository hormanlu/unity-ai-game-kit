namespace AI.GameplayTags
{
    public readonly struct AIGameplayTagDefinition
    {
        public AIGameplayTagDefinition(
            string path,
            string description = null,
            string domain = null,
            string owner = null,
            bool deprecated = false)
        {
            Path = path;
            Description = description;
            Domain = domain;
            Owner = owner;
            Deprecated = deprecated;
        }

        public string Path { get; }

        public string Description { get; }

        public string Domain { get; }

        public string Owner { get; }

        public bool Deprecated { get; }
    }
}
