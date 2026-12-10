using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Rishi {
	// Short controller buzzes so the hand feels what it just did (picked something up, dug, hit a lock).
	// Named strengths keep every interaction on the same scale.
	public static class Haptics {

		public const float Tick = 0.15f;
		public const float Light = 0.3f;
		public const float Medium = 0.5f;
		public const float Firm = 0.75f;

		// sockets and other non-hand interactors are ignored
		public static void Pulse(IXRInteractor interactor, float amplitude, float seconds = 0.06f) {
			if (interactor is XRBaseInputInteractor hand) hand.SendHapticImpulse(amplitude, seconds);
		}
	}
}
