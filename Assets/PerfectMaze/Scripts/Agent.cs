using System;
using System.Collections;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

public class Agent : MonoBehaviour {
    [SerializeField] float moveSpeedCellsPerSec = 6f;

    private void Start() {
        MessageBroker.Default.Receive<MessageAgentMove>()
            .Subscribe(msg => FollowPath(msg.Path, msg.GridToWorld, msg.CellSize))
            .AddTo(this);
    }

    // Gọi để di chuyển agent theo path (tính trên lưới, quy đổi sang world)
    public void FollowPath(IReadOnlyList<Vector2Int> path, System.Func<Vector2Int, Vector3> gridToWorld, float cellSize) {
        StopAllCoroutines();
        Debug.Log("Following path");
        StartCoroutine(CoFollow(path, gridToWorld, cellSize));
    }

    IEnumerator CoFollow(IReadOnlyList<Vector2Int> path, System.Func<Vector2Int, Vector3> gridToWorld, float cellSize) {
        if (path == null || path.Count == 0) yield break;

        transform.position = gridToWorld(path[0]); // đặt ở Start

        for (int i = 1; i < path.Count; i++) {
            Vector3 from = transform.position;
            Vector3 to = gridToWorld(path[i]);
            float dist = Vector3.Distance(from, to);
            float t = 0f;
            float dur = dist / (moveSpeedCellsPerSec * cellSize); // tốc độ theo số ô/giây

            while (t < 1f) {
                t += Time.deltaTime / Mathf.Max(0.0001f, dur);
                transform.position = Vector3.Lerp(from, to, Mathf.Clamp01(t));
                yield return null;
            }
        }
    }
}

public struct MessageAgentMove {
    public IReadOnlyList<Vector2Int> Path;
    public Func<Vector2Int, Vector3> GridToWorld;
    public float CellSize;

    public MessageAgentMove(IReadOnlyList<Vector2Int> path, Func<Vector2Int, Vector3> gridToWorld, float cellSize) {
        Path = path;
        GridToWorld = gridToWorld;
        CellSize = cellSize;
    }
}