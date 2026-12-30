using Godot; 
public struct GunTracerData
{
    public Vector2 Start;
    public Vector2 End;
    public float Intensity;
    public float Age;
    public float Width;
    public float Duration;

    public GunTracerData(Vector2 inStart, Vector2 inEnd, float inIntensity, float inDuration)
    {
        Start = inStart;
        End = inEnd;
        Intensity = inIntensity;
        Age = 0;
        Width = 0;
        Duration = inDuration;
    }
}