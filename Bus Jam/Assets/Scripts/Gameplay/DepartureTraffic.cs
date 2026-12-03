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
            if (IsPullingOut) return lane == DepartureTraffic.UpperLane;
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

        public bool HasLeftBay(int id)
        {
            for (int i = 0; i < _agents.Count; i++)
                if (_agents[i].Id == id)
                    return !_agents[i].IsWaitingInBay;
            return false;
        }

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

        public bool TryChooseLaneSwitch(
            DepartureAgent self,
            float lookahead,
            float sideMargin,
            float minAdvantage,
            IReadOnlyList<(float x, float halfWidth)> occupiedBays,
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

            // Switching to a vertical sprite extends upward toward parked bays near the upper lane;
            // avoid turning vertical directly underneath an occupied bay.
            if (occupiedBays != null)
            {
                for (int i = 0; i < occupiedBays.Count; i++)
                {
                    var bay = occupiedBays[i];
                    if (Math.Abs(self.X - bay.x) < self.VerticalHalfX + bay.halfWidth + 0.05f)
                    {
                        targetLane = self.CurrentLane;
                        return false;
                    }
                }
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
            var blocker = FindBlockerAhead(self, self.CurrentLane);
            if (blocker != null)
            {
                float maxAllowedX = (blocker.X - blocker.HalfX) - self.HalfX - safetyGap;
                if (desiredX > maxAllowedX)
                {
                    blocked = true;
                    blockerSpeed = blocker.IsPullingOut || blocker.IsChangingLane ? 0f : blocker.Speed;
                    return Math.Max(self.X, maxAllowedX);
                }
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
