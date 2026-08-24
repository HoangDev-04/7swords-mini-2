using System;

namespace Code.Application
{
    public static class Constants
    {
        public const int TIME_GAME = 60; // 60 seconds
        public const float END_DELAY_SECONDS = 1.5f;
        //TAG
        public const string PLAYER_TAG = "Player";
        public const string SOLDIER_TAG = "Soldier";
        //LAYER
        public const string LAYER_GROUND = "Ground";

        //INPUT
        public const string INPUT_MAP_PLAYER = "Player";
        public const string INPUT_JUMP = "Jump";
        public const string INPUT_PAUSE = "Pause";
        public const string INPUT_RESTART = "Restart";
        public const string INPUT_START = "Start";

        //ANIMATION
        public const string ANIM_IDLE = "Idle";
        public const string ANIM_RUN = "Run";
        public const string ANIM_JUMP = "Jump";
        public const string ANIM_DIE = "Jump2";

    }
}