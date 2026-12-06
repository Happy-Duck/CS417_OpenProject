using Unity.XR.CoreUtils;
using UnityEngine;

namespace Rishi {
	// Keeps the player on their island. You can wade out into the shallows (seaweed grows down to about 1.6 m),
	// then you stop and can slide along that line. An island's ground carries on about 7 m under the sea and then
	// just ends, and the sea is only a trigger, so before this you could walk off into the void.
	// It only acts while you stand on the island (its ground or its props), never on a ship's deck. If you still end up
	// deep in the water (stepped off a deck onto the shelf, or fell through the world), you're put back on the nearest
	// island's landing. Runs right after XRI's locomotion has moved the body this frame.
	[DefaultExecutionOrder(-200)]
	public class ShoreLimit : MonoBehaviour {

		[Tooltip("How far below sea level the ground under you may get before you stop.")]
		[SerializeField] float maxWadeDepth = 1.8f;
		[Tooltip("How far under your feet to look for what you're standing on (island, deck, or nothing: mid-air).")]
		[SerializeField] float supportReach = 0.3f;
		[Tooltip("Mid-air this soon after being over shallow ground, you drop straight down instead of out over deep water.")]
		[SerializeField] float dropGrace = 0.5f;
		[Tooltip("Head this far under the sea and you're put back ashore.")]
		[SerializeField] float rescueDepth = 6f;
		[Tooltip("Only step back to the last good spot if it's this close; otherwise go to the nearest landing.")]
		[SerializeField] float maxStepBack = 30f;
		[Tooltip("A move this big in one frame is a teleport or the world wrapping, not walking.")]
		[SerializeField] float teleportJump = 5f;

		private enum Support { None, Island, Other }

		private readonly RaycastHit[] hits = new RaycastHit[8];
		// last spot standing on the island over shallow enough ground
		private bool hasGood;
		private Vector3 goodSpot;
		private float goodFeet;
		// last spot over shallow enough ground at all (also mid-air)
		private bool hasShallow;
		private Vector3 shallowSpot;
		private float shallowTime;
		private bool hasLast;
		private bool lastWasGood;
		private Vector3 lastSpot;
		private int skipFrames;

		void Update() {
			if (skipFrames > 0) {
				skipFrames--;
				hasLast = false;
				return;
			}
			if (IslandRoot.All.Count == 0) return;
			XROrigin origin = PlayerRig.Origin;
			CharacterController body = PlayerRig.Body;
			if (origin == null || body == null || !body.enabled) return;

			Transform rig = origin.transform;
			float sea = WaterLevel.Y;
			Vector3 spot = body.bounds.center;
			if (origin.Camera != null && origin.Camera.transform.position.y < sea - rescueDepth) {
				Rescue(spot);
				return;
			}

			bool jumped = hasLast && Flat(spot - lastSpot).magnitude > teleportJump;
			if (jumped) {
				hasGood = false;
				hasShallow = false;
			}
			bool walkedFromGood = hasLast && !jumped && lastWasGood;

			bool valid = IsShallow(spot, sea, out bool overIsland);
			Support support = StandingOn(body, overIsland);

			if (support == Support.Other) {
				// on a deck: not ours to judge
				lastWasGood = false;
				hasShallow = false;
			} else if (valid) {
				if (support == Support.Island) MarkGood(spot, rig.position.y);
				else lastWasGood = false;
				hasShallow = true;
				shallowSpot = spot;
				shallowTime = Time.time;
			} else if (support == Support.Island) {
				// standing too deep (on the seabed, a bank or an underwater prop): slide along the limit, else step
				// back to where it was last shallow (just now, so you don't hop back up onto the rock you dropped off),
				// else to the last good spot
				if (walkedFromGood && TrySlide(rig, ref spot, sea)) {
					MarkGood(spot, rig.position.y);
				} else if (RecentlyShallow) {
					StepOver(rig, ref spot, shallowSpot);
					MarkGood(spot, rig.position.y);
				} else if (hasGood && Flat(goodSpot - spot).magnitude <= maxStepBack) {
					float feet = rig.position.y;
					Shift(rig, new Vector3(goodSpot.x - spot.x, goodFeet - feet, goodSpot.z - spot.z));
					spot = new Vector3(goodSpot.x, spot.y + goodFeet - feet, goodSpot.z);
					lastWasGood = true;
				} else {
					Rescue(spot);
					return;
				}
			} else if (RecentlyShallow) {
				// mid-air (stepped off a bank, a rock or the rowboat) and carried out over deep water:
				// drop straight down over the last shallow spot instead
				StepOver(rig, ref spot, shallowSpot);
				lastWasGood = false;
			} else {
				// falling from somewhere else, or at sea with no island under you: see where you land
				lastWasGood = false;
			}
			lastSpot = spot;
			hasLast = true;
		}

		private bool RecentlyShallow => hasShallow && Time.time - shallowTime < dropGrace;

		// back over a shallow spot, at the same height (still falling) unless that would be under its ground
		private void StepOver(Transform rig, ref Vector3 spot, Vector3 to) {
			float lift = IslandRoot.SeabedAt(to, out float ground) ? Mathf.Max(0f, ground - rig.position.y) : 0f;
			Shift(rig, new Vector3(to.x - spot.x, lift, to.z - spot.z));
			spot = new Vector3(to.x, spot.y + lift, to.z);
		}

		private bool IsShallow(Vector3 p, float sea) {
			return IsShallow(p, sea, out _);
		}

		private bool IsShallow(Vector3 p, float sea, out bool overIsland) {
			overIsland = IslandRoot.SeabedAt(p, out float ground);
			return overIsland && ground >= sea - maxWadeDepth;
		}

		// what the body's capsule rests on: the island (its ground or props), something else (a deck), or nothing
		private Support StandingOn(CharacterController body, bool overIsland) {
			Bounds b = body.bounds;
			// the capsule plus its skin: it can rest on a bank's lip well off its centre line
			float radius = (body.radius + body.skinWidth) * 0.95f;
			float reach = b.extents.y - radius + supportReach;
			int count = Physics.SphereCastNonAlloc(b.center, radius, Vector3.down, hits, reach, ~0, QueryTriggerInteraction.Ignore);
			Collider nearest = null;
			float nearestDist = float.MaxValue;
			for (int i = 0; i < count; i++) {
				Collider c = hits[i].collider;
				// skip the body itself, anything it starts inside, and the gear on the belt or in a hand
				if (c == null || c == body || hits[i].distance <= 0f || c.GetComponentInParent<Gear>() != null) continue;
				if (hits[i].distance < nearestDist) {
					nearestDist = hits[i].distance;
					nearest = c;
				}
			}
			if (nearest != null) return nearest.GetComponentInParent<IslandRoot>() != null ? Support.Island : Support.Other;
			// nothing under the capsule but the body says it's grounded: perched on an island bank's edge
			return body.isGrounded && overIsland ? Support.Island : Support.None;
		}

		private void MarkGood(Vector3 spot, float feet) {
			hasGood = true;
			goodSpot = spot;
			goodFeet = feet;
			lastWasGood = true;
		}

		// how hard a slide leans back up the slope, as a share of the step: a little first, more where the line bends
		private static readonly float[] SlideNudges = { 0.1f, 0.35f, 0.7f };

		// keep the part of this frame's step that runs along the limit: drop the part heading down the seabed's slope,
		// plus a nudge back up it so the slide stays on the shallow side
		private bool TrySlide(Transform rig, ref Vector3 spot, float sea) {
			Vector3 step = Flat(spot - goodSpot);
			if (step.sqrMagnitude < 1e-8f || !IslandRoot.SeabedAt(goodSpot, out float here)) return false;
			const float probe = 0.25f;
			// no ground at all counts as a steep drop
			float dx = IslandRoot.SeabedAt(goodSpot + Vector3.right * probe, out float x1) ? x1 - here : -probe * 4f;
			float dz = IslandRoot.SeabedAt(goodSpot + Vector3.forward * probe, out float z1) ? z1 - here : -probe * 4f;
			Vector3 downhill = new Vector3(-dx, 0f, -dz);
			if (downhill.sqrMagnitude < 1e-8f) return false;
			downhill.Normalize();
			float into = Mathf.Max(0f, Vector3.Dot(step, downhill));
			foreach (float nudge in SlideNudges) {
				Vector3 slide = step - downhill * (into + nudge * step.magnitude);
				Vector3 to = goodSpot + slide;
				if (slide.sqrMagnitude < 1e-8f || !IsShallow(to, sea)) continue;
				Shift(rig, new Vector3(to.x - spot.x, 0f, to.z - spot.z));
				spot = new Vector3(to.x, spot.y, to.z);
				return true;
			}
			return false;
		}

		private void Rescue(Vector3 spot) {
			hasGood = false;
			hasShallow = false;
			hasLast = false;
			IslandRoot island = Nearest(spot);
			// give the queued teleport a few frames to land before judging again
			skipFrames = island != null && PlayerRig.TeleportTo(island) ? 3 : 30;
		}

		private static IslandRoot Nearest(Vector3 p) {
			if (WorldGenerator.Instance != null) return WorldGenerator.Instance.NearestIsland(p);
			IslandRoot best = null;
			float bestDist = float.MaxValue;
			foreach (IslandRoot island in IslandRoot.All) {
				float d = Flat(island.Center - p).sqrMagnitude;
				if (d < bestDist) {
					bestDist = d;
					best = island;
				}
			}
			return best;
		}

		private static void Shift(Transform rig, Vector3 by) {
			rig.position += by;
			Physics.SyncTransforms();
		}

		private static Vector3 Flat(Vector3 v) {
			return new Vector3(v.x, 0f, v.z);
		}
	}
}
