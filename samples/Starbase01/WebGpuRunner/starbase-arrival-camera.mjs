/**
 * Deterministic orbit-to-hangar survey camera path for Starbase 01.
 * This is a presentation previsualization, not a player spawn or Physics trajectory.
 */
export const ARRIVAL_DURATION_MS = 14000;

const KEYFRAMES = [
  { at: 0, yaw: 0.88, pitch: -0.18, distance: 230 },
  { at: 0.46, yaw: 0.43, pitch: -0.05, distance: 118 },
  { at: 1, yaw: 0.06, pitch: -0.14, distance: 48 }
];

const smooth = value => value * value * (3 - 2 * value);

export function sampleArrivalCamera(progress) {
  const t = Math.max(0, Math.min(1, Number.isFinite(progress) ? progress : 0));
  let index = 0;
  while (index < KEYFRAMES.length - 2 && t > KEYFRAMES[index + 1].at) index++;
  const from = KEYFRAMES[index];
  const to = KEYFRAMES[index + 1];
  const local = smooth((t - from.at) / (to.at - from.at));
  return {
    yaw: from.yaw + (to.yaw - from.yaw) * local,
    pitch: from.pitch + (to.pitch - from.pitch) * local,
    distance: from.distance + (to.distance - from.distance) * local
  };
}
