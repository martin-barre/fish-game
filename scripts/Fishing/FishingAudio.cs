using FishGame.Fishing;
using FmodGodot;
using Godot;

namespace FishGame.Audio;

public partial class FishingAudio : Node
{
    private enum SliderState { Forward = 0, ForwardEnd = 1, Backward = 2, BackwardEnd = 3 }
    private enum LeverState { Up = 0, UpEnd = 1, Down = 2, DownEnd = 3, Fight = 4 }

    [Export] public FishingController FishingController { get; set; }
    
    [Export] public FmodEventEmitter3D SliderEmitter { get; set; }
    [Export] public FmodEventEmitter3D LeverEmitter { get; set; }
    [Export] public string SliderParameter { get; set; } = "Slider_Idle";
    [Export] public string LeverParameter { get; set; } = "Lever_Idle";

    private SliderState _sliderState = SliderState.Forward;
    private LeverState _leverState = LeverState.Up;

    public override void _Process(double delta)
    {
        float velocity = FishingController.Active ? FishingController.MoveVelocity : 0f;

        SliderState next = velocity switch
        {
            < 0f => SliderState.Forward,   // s'éloigne de _startZ
            > 0f => SliderState.Backward,  // revient vers _startZ
            // À l'arrêt : la "fin" correspondant au dernier mouvement
            _ => _state == SliderState.Backward ? SliderState.BackwardEnd
                : _state == SliderState.Forward ? SliderState.ForwardEnd
                : _state,
        };

        if (next != _state) Send(next);
    }

    private void Send(SliderState state)
    {
        _state = state;
        
        SliderEmitter.Set($"parameters/{Parameter}", (float)(int)state);
        
        // Filet de sécurité : si l'event s'est arrêté tout seul, on le relance
        if (!SliderEmitter.IsPlaying())
        {
            SliderEmitter.Start();
        }
    }
}