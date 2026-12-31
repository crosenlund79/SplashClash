using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// One frame of intent. Humans, bots and (later) remote peers all drive a participant only through this struct,
    /// so gameplay never asks who is behind the controls.
    /// </summary>
    public struct ParticipantCommand
    {
        /// <summary>World-space planar movement, length 0..1.</summary>
        public Vector3 move;
        /// <summary>World point the participant aims at.</summary>
        public Vector3 aimPoint;
        /// <summary>False when aiming into the sky, where the point is only a direction.</summary>
        public bool aimHasTarget;
        public bool primary, secondary, cancel, jump, sprint, interact, ability, reload;
        /// <summary>-1 = keep, otherwise the balloon size to select.</summary>
        public int selectSize;

        /// <summary>-1 = keep, 0 = class equipment, 1 = water gun.</summary>
        public int slot;

        public static ParticipantCommand Empty { get { return new ParticipantCommand { selectSize = -1, slot = -1 }; } }
    }

    public interface ICommandSource
    {
        void Fill(Participant self, ref ParticipantCommand cmd, float dt);
    }
}
