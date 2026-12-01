using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>The prediction slot: an XRSocketInteractor that tells the lab which card is in it.</summary>
    public class BenchSlot : MonoBehaviour
    {
        [SerializeField] XRSocketInteractor socket;
        [SerializeField] BenchCard freezeCard, noFreezeCard;
        [SerializeField] Renderer slotGlow;
        [SerializeField] Renderer slotHolder;

        public event Action<bool> Placed;       // true = "Freeze" card
        BenchCard current;
        bool syncing;

        public BenchCard Current => current;

        void OnEnable()
        {
            socket.selectEntered.AddListener(OnIn);
            socket.selectExited.AddListener(OnOut);
            socket.hoverEntered.AddListener(OnNear);
            socket.hoverExited.AddListener(OnFar);
            if (freezeCard != null) freezeCard.Activated += Snap;
            if (noFreezeCard != null) noFreezeCard.Activated += Snap;
        }

        void OnDisable()
        {
            socket.selectEntered.RemoveListener(OnIn);
            socket.selectExited.RemoveListener(OnOut);
            socket.hoverEntered.RemoveListener(OnNear);
            socket.hoverExited.RemoveListener(OnFar);
            if (freezeCard != null) freezeCard.Activated -= Snap;
            if (noFreezeCard != null) noFreezeCard.Activated -= Snap;
        }


        // A card near the slot (held by a hand or a ray): the slot lights up softly so the player sees it will catch the card.
        int nearCount;
        public bool CardNear => nearCount > 0;
        void OnNear(HoverEnterEventArgs a) { if (a.interactableObject.transform.GetComponent<BenchCard>() != null) nearCount++; }
        void OnFar(HoverExitEventArgs a) { if (a.interactableObject.transform.GetComponent<BenchCard>() != null) nearCount = Mathf.Max(0, nearCount - 1); }

        void Update()
        {
            Wire();
            if (current != null) return;
            bool near = nearCount > 0 || HeldNear(freezeCard) || HeldNear(noFreezeCard);
            BenchGlow.Emit(slotGlow, near ? new Color(0.25f, 0.55f, 1f) * (1.2f + 0.5f * Mathf.Sin(Time.time * 9f)) : Color.black);
            BenchGlow.Emit(slotHolder, near ? new Color(0.10f, 0.24f, 0.55f) : Color.black);
        }

        // Snap assist: a card held within this distance of the slot lights it up; releasing the card there puts it in the slot.
        const float SnapRadius = 0.34f;
        bool wired;
        bool HeldNear(BenchCard c) => c != null && c.Grab != null && c.Grab.isSelected && !(c.Grab.firstInteractorSelecting is XRSocketInteractor)
                                      && (c.transform.position - socket.transform.position).sqrMagnitude < SnapRadius * SnapRadius;

        void Start() { Wire(); }
        void Wire()
        {
            if (wired || freezeCard == null || freezeCard.Grab == null || noFreezeCard == null || noFreezeCard.Grab == null) return;
            wired = true;
            freezeCard.Grab.selectExited.AddListener(a => { if (!(a.interactorObject is XRSocketInteractor)) OnReleased(freezeCard); });
            noFreezeCard.Grab.selectExited.AddListener(a => { if (!(a.interactorObject is XRSocketInteractor)) OnReleased(noFreezeCard); });
        }

        void OnReleased(BenchCard card)
        {
            if (card == current || card.Grab.isSelected) return;
            if ((card.transform.position - socket.transform.position).sqrMagnitude < SnapRadius * SnapRadius) Put(card);
        }

        void OnIn(SelectEnterEventArgs a)
        {
            var card = a.interactableObject.transform.GetComponent<BenchCard>();
            if (card == null) return;
            current = card;
            BenchGlow.Emit(slotGlow, new Color(0.25f, 0.55f, 1f) * 1.2f);
            BenchGlow.Emit(slotHolder, Color.black);
            if (!syncing)
            {
                BenchSound.PlayAt(BenchSound.Snap, socket.transform.position, 0.7f);
                if (card.LastHand != null && Time.time - card.LastHandTime < 2f) HapticsHelper.Pulse(card.LastHand, 0.6f, 0.12f);
                Placed?.Invoke(card.freeze);
            }
        }


        void OnOut(SelectExitEventArgs a)
        {
            var card = a.interactableObject.transform.GetComponent<BenchCard>();
            if (card == current) { current = null; BenchGlow.Emit(slotGlow, Color.black); }
        }

        void Snap(BenchCard card) => Put(card);

        // Trigger pressed while holding a card: it jumps into the slot (also the way to use the slot with the ray in the simulator).
        BenchCard takeFromHand;

        void Put(BenchCard card)
        {
            if (card == null || current == card) return;
            takeFromHand = card;
            Show(card.freeze);                                           // one card at a time: the old one leaves first
        }

        // ---- showing the model's prediction. Requests are queued so a card is never half way out when the next change arrives.
        bool? wanted;
        bool dirty;
        Coroutine routine;

        /// <summary>Show the prediction from the model: the matching card in the slot, or the slot empty (cards go home).</summary>
        public void Show(bool? freeze)
        {
            wanted = freeze; dirty = true;
            if (routine == null) routine = StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            while (dirty)
            {
                dirty = false;
                var want = !wanted.HasValue ? null : wanted.Value ? freezeCard : noFreezeCard;
                if (current != null && current != want) yield return EjectAndHome(current);
                if (want != null && current != want)
                {
                    if (want != takeFromHand && want.Grab.isSelected && want.Grab.firstInteractorSelecting != (IXRSelectInteractor)socket) continue;   // never take a card out of a hand (unless its trigger was pressed)
                    syncing = want != takeFromHand;                         // a card the player snapped is reported like a dropped one
                    socket.StartManualInteraction((IXRSelectInteractable)want.Grab);
                    yield return null;
                    syncing = false;
                    takeFromHand = null;
                }
            }
            routine = null;
        }

        // Switching the socket off lets go of the card; it goes home; then the socket is on again (it would otherwise take the card straight back).
        IEnumerator EjectAndHome(BenchCard card)
        {
            socket.socketActive = false;
            yield return new WaitForSeconds(0.15f);
            card.ReturnHome();
            yield return new WaitForSeconds(0.45f);
            socket.socketActive = true;
            if (current == card) current = null;
        }
    }
}
