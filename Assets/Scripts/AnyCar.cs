using UnityEngine;

/// <summary>Reads the original car (Car_Script_2) or its weight shift copy (Car_Script_3), so the camera, sounds, lights and race work with both.</summary>
public readonly struct AnyCar
{
    readonly Car_Script_2 original;
    readonly Car_Script_3 weightShift;

    public AnyCar(Component on)
    {
        original = on.GetComponent<Car_Script_2>();
        weightShift = on.GetComponent<Car_Script_3>();
    }

    public bool drift => original ? original.drift : weightShift.drift;
    public bool isGrounded => original ? original.isGrounded : weightShift.isGrounded;
    public float currentSpeed => original ? original.currentSpeed : weightShift.currentSpeed;
    public float angleOfDrift => original ? original.angleOfDrift : weightShift.angleOfDrift;
    public bool Braking => original ? original.Braking : weightShift.Braking;

    /// <summary>Off: no more driving input, the car rolls out.</summary>
    public void TakeInput(bool on)
    {
        if (original) original.isAiCar = !on;
        else weightShift.isAiCar = !on;
        if (on) return;
        if (original) original.throttle = original.steer = 0;
        else weightShift.throttle = weightShift.steer = 0;
    }

    public void ResetCheckPoints(Vector3 position, Vector3 forward)
    {
        if (original) original.ResetCheckPoints(position, forward);
        else weightShift.ResetCheckPoints(position, forward);
    }
}
