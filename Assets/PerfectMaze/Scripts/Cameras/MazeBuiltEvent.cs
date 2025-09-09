// MazeBuiltEvent.cs

using UnityEngine;

namespace MazeCam {
    public enum MazePlane {
        XY,
        XZ
    } // XY = 2D top-down (camera nhìn -Z), XZ = 3D top-down (camera nhìn -Y)

    /// <summary>
    /// Phát sự kiện này khi mê cung đã build xong.
    /// origin: góc trái-dưới (XY) hoặc trái-trước (XZ) của mê cung trong thế giới.
    /// width/height: số ô; cellSize: kích thước 1 ô (world unit).
    /// </summary>
    public readonly struct MazeBuiltEvent {
        public readonly int width;
        public readonly int height;
        public readonly float cellSize;
        public readonly Vector3 origin;
        public readonly MazePlane plane;

        public MazeBuiltEvent(int width, int height, float cellSize, Vector3 origin, MazePlane plane = MazePlane.XY) {
            this.width = width;
            this.height = height;
            this.cellSize = cellSize;
            this.origin = origin;
            this.plane = plane;
        }

        public Bounds GetWorldBounds() {
            float w = width * cellSize;
            float h = height * cellSize;

            if (plane == MazePlane.XY) {
                // XY: chiều ngang = w theo X, chiều cao = h theo Y
                var center = origin + new Vector3(w * 0.5f, h * 0.5f, 0f);
                var size = new Vector3(w, h, 0.01f); // Z rất mỏng
                return new Bounds(center, size);
            }
            else // XZ
            {
                // XZ: chiều ngang = w theo X, chiều cao = h theo Z
                var center = origin + new Vector3(w * 0.5f, 0f, h * 0.5f);
                var size = new Vector3(w, 0.01f, h); // Y rất mỏng
                return new Bounds(center, size);
            }
        }
    }
}