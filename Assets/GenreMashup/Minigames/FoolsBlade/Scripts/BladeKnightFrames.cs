using System;
using UnityEngine;

namespace GenreMashup.FoolsBlade
{
    internal sealed class BladeKnightFrames : IDisposable
    {
        public float PivotX { get; }
        public bool HasGuard => _clips[4].Length > 0;
        private readonly Sprite[][] _clips;
        public bool Available => _clips[0].Length > 0;

        public BladeKnightFrames(string fighter, int visibleHeight = 86, float pivotX = .25f)
        {
            PivotX = pivotX;
            string folder = $"TournamentKnights/{fighter}/";
            _clips = new[] { Clip("Idle"), Clip("Slash"), Clip("Heavy"), Clip("Thrust"), Clip("Guard"), Clip("Hit"), Clip("Fall") };
            Sprite[] Clip(string name) => Load(folder + name, visibleHeight, pivotX);
        }

        public Sprite Frame(BladeCue cue, Suit suit, bool active, bool fallen, float progress, float clock)
        {
            int clip = fallen ? 6 : !active ? 0 : cue switch
            {
                BladeCue.Strike => suit switch { Suit.Clubs => 2, Suit.Diamonds => 3, _ => 1 },
                BladeCue.Parry => 4,
                BladeCue.Hit => 5,
                _ => 0
            };
            if (clip is 2 or 3 && _clips[clip].Length == 0) clip = 1;
            var frames = _clips[clip];
            if (frames.Length == 0)
            {
                clip = 0;
                frames = _clips[0];
            }
            int index = clip == 0 ? (int)(clock * 7) % frames.Length :
                Mathf.Min(frames.Length - 1, (int)(Mathf.Clamp01(progress) * frames.Length));
            return frames[index];
        }

        private static Sprite[] Load(string path, int visibleHeight, float pivotX)
        {
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null || texture.width % texture.height != 0)
                return Array.Empty<Sprite>();
            int cell = texture.height;
            int height = Mathf.Clamp(visibleHeight, 1, cell);
            var frames = new Sprite[texture.width / cell];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(texture, new Rect(i * cell, 0, cell, height),
                    new Vector2(pivotX, 0), 100, 0, SpriteMeshType.FullRect);
            return frames;
        }

        public void Dispose()
        {
            foreach (var clip in _clips)
                foreach (var frame in clip)
                    UnityEngine.Object.Destroy(frame);
        }
    }
}
