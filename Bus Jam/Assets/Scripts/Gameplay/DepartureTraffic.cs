using System;
using System.Collections.Generic;

namespace BusJam
{
    public sealed class DepartureAgent
    {
        public readonly int Id;
        public readonly float HalfX;
        public readonly float VerticalHalfX;
        public float X;
        public float Speed;
        public int CurrentLane;
        public int TargetLane;
        public bool IsWaitingInBay;
        public bool IsPullingOut;
        public bool IsChangingLane;

        public DepartureAgent(int id, float x, float halfX, float verticalHalfX)
        {
            Id = id;
            X = x;
            HalfX = halfX;
            VerticalHalfX = verticalHalfX;
            CurrentLane = DepartureTraffic.UpperLane;
            TargetLane = DepartureTraffic.UpperLane;
            IsWaitingInBay = true;
        }

        public bool OccupiesLane(int lane)
        {
            if (IsWaitingInBay) return false;
            if (IsPullingOut) return lane == DepartureTraffic.UpperLane || lane == TargetLane;
            if (IsChangingLane) return lane == CurrentLane || lane == TargetLane;
            return lane == CurrentLane;
        }
    }

    public sealed class DepartureTraffic
    {
        public const int UpperLane = 0;
        public const int LowerLane = 1;

        private readonly List<DepartureAgent> _agents = new();

        public DepartureAgent Register(int id, float x, float halfX, float verticalHalfX)
        {
            var agent = new DepartureAgent(id, x, halfX, verticalHalfX);
            _agents.Add(agent);
            return agent;
        }

        public void Unregister(DepartureAgent agent) => _agents.Remove(agent);

        public void Clear() => _agents.Clear();

        public bool CanPullOut(DepartureAgent self, float safetyGap, float pullOutDuration, float acceleration)
        {
            float myLeft = self.X - self.HalfX;
            float myRight = self.X + self.HalfX;
            float myVertLeft = self.X - self.VerticalHalfX;
            float myVertRight = self.X + self.VerticalHalfX;
            float accelReach = 0.5f * acceleration * pullOutDuration * pullOutDuration;

            for (int i = 0; i < _agents.Count; i++)
            {
                var other = _agents[i];
                if (other == self) continue;

                float otherRear = other.X - other.HalfX;
                float otherFront = other.X + other.HalfX;
                float otherReach = other.IsPullingOut || other.IsChangingLane
                    ? 0f
                    : other.Speed * pullOutDuration + accelReach;

                // Do not pull down into the upper lane onto an approaching/passing vehicle.
                if (other.OccupiesLane(UpperLane) &&
                    otherRear < myRight + safetyGap &&
                    otherFront + safetyGap > myLeft)
                    return false;

                // Do not drop a vertical vehicle nose onto a lower-lane vehicle that is under or will reach this bay during pull-out.
                if (other.OccupiesLane(LowerLane) &&
                    otherRear < myVertRight + safetyGap &&
                    otherFront + otherReach + safetyGap > myVertLeft)
                    return false;
            }

            return true;
        }

        public int ChoosePullOutLane(
            DepartureAgent self,
            float lookahead,
            float sideMargin,
            float minAdvantage,
            float lowerManeuverDuration,
            float acceleration,
            float safetyGap)
        {
            var upperBlocker = FindBlockerAhead(self, UpperLane);
            if (upperBlocker == null) return UpperLane;

            float upperGap = (upperBlocker.X - upperBlocker.HalfX) - (self.X + self.HalfX);
            if (upperGap >= lookahead) return UpperLane;

            // Upper lane ahead is occupied: reverse straight into lower lane in one maneuver if safe and clearer.
            float accelReach = 0.5f * acceleration * lowerManeuverDuration * lowerManeuverDuration;
            for (int i = 0; i < _agents.Count; i++)
            {
                var other = _agents[i];
                if (other == self || !other.OccupiesLane(LowerLane)) continue;

                float otherRear = other.X - other.HalfX;
                float otherFront = other.X + other.HalfX;
                float otherReach = other.IsPullingOut || other.IsChangingLane
                    ? 0f
                    : other.Speed * lowerManeuverDuration + accelReach;

                if (otherRear < self.X + self.HalfX + sideMargin &&
                    otherFront + otherReach + sideMargin > self.X - self.HalfX)
                    return UpperLane;
            }

            var lowerBlocker = FindBlockerAhead(self, LowerLane);
            if (lowerBlocker != null)
            {
                float lowerGap = (lowerBlocker.X - lowerBlocker.HalfX) - (self.X + self.HalfX);
                if (lowerGap <= upperGap + minAdvantage) return UpperLane;
            }

            return LowerLane;
        }

        public bool TryChooseLaneSwitch(
            DepartureAgent self,
            float lookahead,
            float sideMargin,
            float minAdvantage,
            out int targetLane)
        {
            var blocker = FindBlockerAhead(self, self.CurrentLane);
            if (blocker == null)
            {
                targetLane = self.CurrentLane;
                return false;
            }

            float currentGap = (blocker.X - blocker.HalfX) - (self.X + self.HalfX);
            if (currentGap >= lookahead)
            {
                targetLane = self.CurrentLane;
                return false;
            }

            int altLane = self.CurrentLane == UpperLane ? LowerLane : UpperLane;
            for (int i = 0; i < _agents.Count; i++)
            {
                var other = _agents[i];
                if (other == self || !other.OccupiesLane(altLane)) continue;
                if (other.X + other.HalfX + sideMargin > self.X - self.HalfX &&
                    other.X - other.HalfX < self.X + self.HalfX + sideMargin)
                {
                    targetLane = self.CurrentLane;
                    return false;
                }
            }

            var altBlocker = FindBlockerAhead(self, altLane);
            if (altBlocker != null)
            {
                float altGap = (altBlocker.X - altBlocker.HalfX) - (self.X + self.HalfX);
                if (altGap <= currentGap + minAdvantage)
                {
                    targetLane = self.CurrentLane;
                    return false;
                }
            }

            targetLane = altLane;
            return true;
        }

        public float ClampAdvanceX(
            DepartureAgent self,
            float desiredX,
            float safetyGap,
            out bool blocked,
            out float blockerSpeed)
        {
            float maxAllowedX = float.MaxValue;
            float bestBlockerSpeed = 0f;

            void ApplyLaneLimit(int lane)
            {
                var blocker = FindBlockerAhead(self, lane);
                if (blocker == null) return;
                float limit = (blocker.X - blocker.HalfX) - self.HalfX - safetyGap;
                if (limit < maxAllowedX)
                {
                    maxAllowedX = limit;
                    bestBlockerSpeed = blocker.IsPullingOut || blocker.IsChangingLane ? 0f : blocker.Speed;
                }
            }

            ApplyLaneLimit(self.CurrentLane);
            if (self.IsChangingLane && self.TargetLane != self.CurrentLane)
                ApplyLaneLimit(self.TargetLane);

            // A vertical vehicle still reversing/turning out of a bay dips briefly into the lower lane's Y band.
            if (self.CurrentLane == LowerLane || (self.IsChangingLane && self.TargetLane == LowerLane))
            {
                for (int i = 0; i < _agents.Count; i++)
                {
                    var other = _agents[i];
                    if (other == self || !other.IsPullingOut || other.X <= self.X) continue;
                    float pullLimit = (other.X - other.VerticalHalfX) - self.HalfX - safetyGap;
                    if (pullLimit < maxAllowedX)
                    {
                        maxAllowedX = pullLimit;
                        bestBlockerSpeed = 0f;
                    }
                }
            }

            if (desiredX > maxAllowedX)
            {
                blocked = true;
                blockerSpeed = bestBlockerSpeed;
                return Math.Max(self.X, maxAllowedX);
            }

            blocked = false;
            blockerSpeed = 0f;
            return desiredX;
        }

        private DepartureAgent FindBlockerAhead(DepartureAgent self, int lane)
        {
            DepartureAgent closest = null;
            float bestX = float.MaxValue;
            for (int i = 0; i < _agents.Count; i++)
            {
                var other = _agents[i];
                if (other == self || !other.OccupiesLane(lane) || other.X <= self.X) continue;
                if (other.X < bestX)
                {
                    bestX = other.X;
                    closest = other;
                }
            }

            return closest;
        }
    }
}
