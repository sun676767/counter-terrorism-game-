using UnityEngine;

// A lab test bench. It builds its own little world when its scene plays alone, and stands down
// when a RaidGame is present (the lab scene was added to the base scene), leaving only the
// lab's module objects active. Derived benches implement Build() instead of Awake().
public abstract class RaidSandbox : MonoBehaviour
{
    public bool Standalone { get; private set; }

    void Awake()
    {
        if (FindAnyObjectByType<RaidGame>(FindObjectsInactive.Include))
        {
            gameObject.SetActive(false);
            return;
        }
        Standalone = true;
        Build();
    }

    protected abstract void Build();
}
