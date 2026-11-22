namespace LightSwitch
{
    /// <summary>
    /// Anything the light wand's beam can switch on: the neuron, the Gate's channel, the algae.
    /// The wand calls SetIlluminated(true) while its beam hits the target and SetIlluminated(false) when it stops.
    /// </summary>
    public interface ILightTarget
    {
        void SetIlluminated(bool lit);
    }
}
