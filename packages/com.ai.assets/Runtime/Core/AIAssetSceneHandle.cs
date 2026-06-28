namespace AI.Assets
{
    public readonly struct AIAssetSceneHandle
    {
        internal AIAssetSceneHandle(string key, object releaseToken)
        {
            Key = key;
            ReleaseToken = releaseToken;
        }

        public string Key { get; }

        public bool IsValid => !string.IsNullOrWhiteSpace(Key) && ReleaseToken != null;

        internal object ReleaseToken { get; }
    }
}
