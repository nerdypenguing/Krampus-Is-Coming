using UnityEngine;

public interface IPushable
{
    void ApplyExternalPush(Vector2 pushAmount, Transform pusher);
}
