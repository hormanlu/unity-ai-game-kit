using AI.Core.Subsystem;
using UnityEngine;

public sealed class BootstrapEntry : MonoBehaviour
{
    [SerializeField] private bool bootstrapOnStart = true;

    private void Start()
    {
        if (!bootstrapOnStart)
        {
            return;
        }

        AISubsystemRuntime.Bootstrap();
    }
}
