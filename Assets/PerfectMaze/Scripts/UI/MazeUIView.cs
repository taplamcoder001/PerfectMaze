using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MazeUIView : MonoBehaviour {
    private const int MIN_VALUE = 6;

    public TMP_InputField widthInput;
    public TMP_InputField heightInput;
    public Button renderButton;
    public Button findPathButton;
    public Button agentRunButton;

    private MazeViewModel _vm;
    private CompositeDisposable _disposables = new CompositeDisposable();

    public void Init(MazeViewModel vm) {
        _vm = vm;

        // Bind UI → VM
        widthInput.onEndEdit.AsObservable()
            .Subscribe(text => ValidateAndFix(widthInput, text))
            .AddTo(this);

        heightInput.onEndEdit.AsObservable()
            .Subscribe(text => ValidateAndFix(heightInput, text))
            .AddTo(this);

        renderButton.OnClickAsObservable()
            .Subscribe(_ => { _vm.RenderMapCommand.Execute(); })
            .AddTo(_disposables);

        findPathButton.OnClickAsObservable()
            .Subscribe(_ => _vm.FindPathCommand.Execute())
            .AddTo(_disposables);

        agentRunButton.OnClickAsObservable()
            .Subscribe(_ => _vm.AgentRunCommand.Execute())
            .AddTo(_disposables);

        // Bind VM → UI
        _vm.Width.Subscribe(v => widthInput.text = v.ToString()).AddTo(_disposables);
        _vm.Height.Subscribe(v => heightInput.text = v.ToString()).AddTo(_disposables);
    }

    void ValidateAndFix(TMP_InputField field, string text) {
        int value;
        if (!int.TryParse(text, out value) || value < MIN_VALUE) {
            value = MIN_VALUE;
        }

        field.text = value.ToString();

        if (field == widthInput) {
            _vm.Width.Value = value;
        }
        else if (field == heightInput) {
            _vm.Height.Value = value;
        }
    }


    void OnDestroy() {

        _disposables.Dispose();
    }
}