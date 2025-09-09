public class MazeModel {
    public int Width { get; private set; }
    public int Height { get; private set; }

    public MazeModel(int width, int height) {
        Width = width;
        Height = height;
    }

    public void UpdateSize(int width, int height) {
        Width = width;
        Height = height;
    }
}