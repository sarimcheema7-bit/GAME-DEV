// A pooled object coming back into play: reset whatever its last life changed
public interface IPoolable
{
    void OnSpawn();
}
