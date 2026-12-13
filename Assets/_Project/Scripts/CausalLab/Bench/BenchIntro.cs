using UnityEngine;
namespace LightSwitch
{
    /// <summary>Shared controls for the crystal-ball video introduction.</summary>
    public sealed class BenchIntro : MonoBehaviour
    {
        public BenchCrystalBall crystal;
        public bool AutoStart=>false;
        public bool Playing=>crystal!=null && crystal.Playing;
        public BenchBoard Board {get;set;}
        public void Build(CausalLabController lab,BenchPartner partner,BenchGuide guide,BenchMouseMonitor monitor,CircuitView circuit,BenchBell bell,Palette palette)
        {if(crystal!=null)crystal.Bind(this,lab,partner,monitor);}
        public void Play(){if(crystal!=null)crystal.Play();}
        public void Skip(){if(crystal!=null)crystal.Skip();}
        public void SkipOrStart(){Skip();}
        public void RecenterVRPanels(){} // The exhibit is furniture and never follows the camera.
    }
}
