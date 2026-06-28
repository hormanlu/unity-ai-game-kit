using System;

namespace AI.Runtime
{
    [Serializable]
    public sealed class AIGameDataSettings
    {
        public string StreamingAssetsRelativePath { get; set; } = "GameData";

        public bool LoadOnStart { get; set; } = true;
    }
}
