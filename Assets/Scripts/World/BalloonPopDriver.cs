using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tiny driver for balloon-pop debris: flings the shard children with
/// random velocities, spins them, and destroys the whole group after a
/// fraction of a second. Created by <see cref="ShootableTarget"/>.
/// </summary>
public class BalloonPopDriver : MonoBehaviour
{
    private readonly List<Vector3> _velocities = new List<Vector3>();
    private readonly List<Transform> _shards = new List<Transform>();
    private float _life = 0.45f;

    public void Init(List<Transform> shards)
    {
        _shards.AddRange(shards);
        for (int i = 0; i < shards.Count; i++)
        {
            Vector3 v = Random.onUnitSphere * Random.Range(1.5f, 3.5f);
            v.y += 1.5f;
            _velocities.Add(v);
        }
    }

    private void Update()
    {
        _life -= Time.deltaTime;
        for (int i = 0; i < _shards.Count; i++)
        {
            Transform shard = _shards[i];
            if (shard == null || i >= _velocities.Count) continue;
            Vector3 v = _velocities[i];
            v.y -= 7f * Time.deltaTime;
            _velocities[i] = v;
            shard.position += v * Time.deltaTime;
            shard.Rotate(240f * Time.deltaTime, 180f * Time.deltaTime, 0f);
        }
        if (_life <= 0f) Destroy(gameObject);
    }
}
