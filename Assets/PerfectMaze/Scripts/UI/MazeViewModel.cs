using UniRx;

public class MazeViewModel {
    // Reactive dữ liệu
    public readonly ReactiveProperty<int> Width = new ReactiveProperty<int>(20);
    public readonly ReactiveProperty<int> Height = new ReactiveProperty<int>(20);

    // Command (nút bấm)
    public readonly ReactiveCommand RenderMapCommand = new ReactiveCommand();
    public readonly ReactiveCommand FindPathCommand = new ReactiveCommand();
    public readonly ReactiveCommand AgentRunCommand = new ReactiveCommand();

    private readonly MazeModel _model;
    private readonly GridMap _renderer;

    public MazeViewModel(MazeModel model, GridMap renderer){
        _model = model;
        _renderer = renderer;

        RenderMapCommand.Subscribe(_ => RenderMap());
        FindPathCommand.Subscribe(_ => FindPath());
        AgentRunCommand.Subscribe(_ => RunAgent()); 
    }

    private void RenderMap() {
        _model.UpdateSize(Width.Value, Height.Value);
        _renderer.BuildAndPaint(_model.Width, _model.Height);
    }

    private void FindPath() {
        _renderer.FindPath();
    }
    
    private void RunAgent()
    {
        var path = _renderer.GetLastPath();
        if (path == null || path.Count == 0) return;

        MessageBroker.Default.Publish(new MessageAgentMove(
            path,
            _renderer.GridToWorldFunc,
            _renderer.CellSize
        ));
    }
}