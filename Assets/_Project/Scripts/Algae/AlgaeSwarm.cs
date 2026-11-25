using TMPro;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Scene "Algae" (Hegemann): a small swarm of green algae swims about at random. While the wand's blue light
    /// is on, algae inside the beam turn and swim toward the light (positive phototaxis); algae outside it keep
    /// wandering. Light off: they drift apart again. In real algae the light sensor is the eyespot, where
    /// channelrhodopsins sit. Simplified educational model: speeds, turning and the cone are made up for clarity.
    /// </summary>
    public class AlgaeSwarm : MonoBehaviour
    {
        [SerializeField] GameObject algaePrefab;
        [SerializeField] LightWand wand;
        [SerializeField] TMP_Text statusText;
        [SerializeField] int count = 18;
        [SerializeField] Vector3 halfSize = new Vector3(1.3f, 0.7f, 0.8f);   // swimming box around this object
        [SerializeField] float algaeScale = 0.07f;
        [SerializeField] float swimSpeed = 0.16f;
        [SerializeField] float turnRate = 140f;        // degrees per second toward the wanted direction
        [SerializeField] float beamHalfAngle = 22f;    // degrees: how wide the beam is for the algae
        [SerializeField] float stopDistance = 0.5f;    // they gather this far in front of the wand tip

        class Cell { public Transform t; public Vector3 wander; public float retarget, speedMul, roll; public bool inBeam; }
        Cell[] cells;
        int inBeam;

        public int Count => cells == null ? 0 : cells.Length;
        public int InBeam => inBeam;
        public Vector3 Centre => transform.position;

        void Start() => Spawn();

        void Spawn()
        {
            if (algaePrefab == null) return;
            cells = new Cell[count];
            for (int i = 0; i < count; i++)
            {
                var go = Instantiate(algaePrefab, transform);
                go.name = "Algae " + (i + 1);
                go.transform.localScale = Vector3.one * algaeScale;
                var c = new Cell { t = go.transform, speedMul = Random.Range(0.7f, 1.3f), roll = Random.Range(-1f, 1f) * 90f };
                go.transform.position = RandomPoint();
                go.transform.rotation = Random.rotation;
                c.wander = Random.onUnitSphere;
                c.retarget = Random.Range(0.5f, 2.5f);
                cells[i] = c;
            }
        }

        Vector3 RandomPoint()
        {
            return transform.position + new Vector3(Random.Range(-1f, 1f) * halfSize.x, Random.Range(-1f, 1f) * halfSize.y, Random.Range(-1f, 1f) * halfSize.z);
        }

        /// <summary>Put them back at random places (Demo Mode reset).</summary>
        public void Scatter()
        {
            if (cells == null) return;
            foreach (var c in cells) { c.t.position = RandomPoint(); c.t.rotation = Random.rotation; c.wander = Random.onUnitSphere; }
        }

        void Update()
        {
            if (cells == null) return;
            bool light = wand != null && wand.IsLightOn && wand.Tip != null;
            Vector3 origin = light ? wand.Tip.position : Vector3.zero;
            Vector3 axis = light ? wand.Tip.forward : Vector3.forward;
            float dt = Time.deltaTime;
            inBeam = 0;

            foreach (var c in cells)
            {
                Vector3 pos = c.t.position;
                c.inBeam = false;
                Vector3 want;
                float speed = swimSpeed * c.speedMul;
                if (light)
                {
                    Vector3 toAlgae = pos - origin;
                    float ang = Vector3.Angle(axis, toAlgae);
                    c.inBeam = ang < beamHalfAngle && toAlgae.magnitude > 0.1f;
                }
                if (c.inBeam)
                {
                    inBeam++;
                    want = (origin - pos).normalized;                 // swim toward the light source
                    speed *= 2.2f;
                    if ((pos - origin).magnitude < stopDistance) speed *= 0.05f;     // gathered: hover, facing the light
                }
                else
                {
                    c.retarget -= dt;
                    if (c.retarget <= 0f) { c.retarget = Random.Range(1f, 3f); c.wander = (c.wander + Random.onUnitSphere * 0.9f).normalized; }
                    want = c.wander;
                    // soft wall: turn back toward the middle when near the edge of the swimming box
                    Vector3 rel = pos - transform.position;
                    if (Mathf.Abs(rel.x) > halfSize.x || Mathf.Abs(rel.y) > halfSize.y || Mathf.Abs(rel.z) > halfSize.z)
                        want = (transform.position - pos).normalized;
                }
                var look = Quaternion.LookRotation(want, Vector3.up);
                c.t.rotation = Quaternion.RotateTowards(c.t.rotation, look, turnRate * dt);
                c.t.position += c.t.forward * speed * dt;
                c.t.Rotate(0f, 0f, c.roll * dt, Space.Self);          // slow roll, like real swimming
            }
            Refresh(light);
        }

        void Refresh(bool light)
        {
            if (statusText == null) return;
            string l = light ? "<color=#7FE0FF><b>ON</b></color>" : "off";
            statusText.text = $"Light: {l}\nAlgae in the beam: <b>{inBeam}</b> of {cells.Length}\n" +
                              (inBeam > 0 ? "They swim toward the light." : "They swim about at random.");
        }
    }
}
