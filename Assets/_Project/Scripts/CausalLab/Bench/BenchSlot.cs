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

        public event Action<bool> Placed;       // true = "Freeze" card
        BenchCard current;
        bool syncing;

        public BenchCard Current => current;

        void OnEnable()
        {
            socket.selectEntered.AddListener(OnIn);
            socket.selectExited.AddListener(OnOut);
            if (freezeCard != null) freezeCard.Activated += Snap;
            if (noFreezeCard != null) noFreezeCard.Activated += Snap;
        }

        void OnDisable()
        {
            socket.selectEntered.RemoveListener(OnIn);
            socket.selectExited.RemoveListener(OnOut);
            if (freezeCard != null) freezeCard.Activated -= Snap;
            if (noFreezeCard != null) noFreezeCard.Activated -= Snap;
        }

        void OnIn(SelectEnterEventArgs a)
        {
            var card = a.interactableObject.transform.GetComponent<BenchCard>();
            if (card == null) return;
            current = card;
            BenchGlow.Emit(slotGlow, new Color(0.25f, 0.55f, 1f) * 1.2f);
            if (!syncing) Placed?.Invoke(card.freeze);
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
