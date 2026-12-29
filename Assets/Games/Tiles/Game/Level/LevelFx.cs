using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // What all parts of a level's view share: pictures, sounds, lights, and pieces that fly apart. Places are in units from the middle of the screen, y down.
    public class LevelFx
    {
        struct Shard { public Sprite Sprite; public Vector2 At, Speed; public Color Color; public float Gravity, Size, Angle, Spin, Age, Life; }

        const int MostShards = 90;
        const float Fades = 0.7f; // of its life, then a piece goes out

        public readonly TilesLookAsset Look;
        public readonly LevelScreen Screen;
        public readonly Flashes Under = new(), Over = new(); // drawn under and over the stamps

        readonly Painter _painter;
        readonly SoundPlayer _sounds;
        readonly List<Shard> _shards = new();

        public LevelFx(TilesLookAsset look, Painter painter, SoundPlayer sounds, LevelScreen screen) => (Look, _painter, _sounds, Screen) = (look, painter, sounds, screen);

        // The mail bag: its foot, and how large it is beside its picture.
        public Vector2 Bag { get; set; }
        public float BagSize { get; set; } = 1;
        public Vector2 BagMouth => Bag - new Vector2(0, Look.BagOpen.rect.height / Look.PxPerUnit * Look.Clear.BagMouth * BagSize);

        public void Clear()
        {
            _shards.Clear();
            Under.Clear();
            Over.Clear();
            Screen.Clear();
        }

        public void Hit(int strength, Vector2 at) => Screen.Hit(strength, _painter.transform.TransformPoint(_painter.Place(at)));

        public void Step(float dt)
        {
            Under.Step(dt);
            for (int i = _shards.Count - 1; i >= 0; i--)
            {
                var s = _shards[i];
                s.Age += dt;
                s.Speed.y += s.Gravity * dt;
                s.At += s.Speed * dt;
                s.Angle += s.Spin * dt;
                _shards[i] = s;
                if (s.Age < s.Life) continue;
                _shards[i] = _shards[^1];
                _shards.RemoveAt(_shards.Count - 1);
            }
        }

        public void DrawShards()
        {
            for (int i = 0; i < _shards.Count; i++)
            {
                var s = _shards[i];
                Draw(s.Sprite, s.At, Vector2.one * s.Size, s.Color.Faded(Mathf.Clamp01((1 - s.Age / s.Life) / (1 - Fades))), s.Angle);
            }
        }

        // colors = null: as they are painted. part = of their number.
        public void Shatter(Sprite[] sprites, Vector2 at, ShardLook look, Color[] colors = null, float part = 1, float size = 1)
        {
            int count = Mathf.RoundToInt(look.Count * part);
            for (int i = 0; i < count && _shards.Count < MostShards; i++)
                _shards.Add(new Shard
                {
                    Sprite = sprites[i % sprites.Length], At = at, Speed = Random.insideUnitCircle * look.Speed - new Vector2(0, look.Up * Random.Range(0.5f, 1)), Gravity = look.Gravity,
                    Color = colors == null ? Color.white : colors[i % colors.Length], Size = Random.Range(look.MinSize, look.MaxSize) * size, Life = look.Life * Random.Range(0.7f, 1),
                    Angle = Random.value * 2 * Mathf.PI, Spin = Random.Range(-look.Spin, look.Spin) * Mathf.Deg2Rad,
                });
        }

        // A light that obeys Reduce motion.
        public void Flash(Sprite sprite, Vector2 at, Color color, FlashLook look, float scale = 1) => Over.Add(sprite, at, color.Faded(Screen.Light), look, scale);

        // scale = beside the size of the picture. A sprite's pivot comes to the place.
        public void Draw(Sprite sprite, Vector2 at, Vector2 scale, Color color, float angle = 0, bool light = false) =>
            _painter.Draw(sprite, at, sprite.rect.size * scale / Look.PxPerUnit, color, angle, light);

        // size = units of the block of a stamp.
        public void DrawOnStamp(Sprite sprite, Vector2 at, Vector2 size, Color color, float angle = 0, bool light = false) =>
            Draw(sprite, at, size * (Look.PxPerUnit / Look.BlockPx), color, angle, light);

        public void Play(SoundsAsset.Cue cue)
        {
            if (cue.Clips.Length == 0) return;
            int pick = cue.Last < 0 || cue.Clips.Length == 1 ? Random.Range(0, cue.Clips.Length) : (cue.Last + Random.Range(1, cue.Clips.Length)) % cue.Clips.Length;
            cue.Last = pick;
            _sounds.Play(cue.Clips[pick], cue.Gap, pitch: 1 + Random.Range(-cue.Spread, cue.Spread));
        }

        // One of a rising row, the last one for all that is higher.
        public void Play(AudioClip[] row, int step)
        {
            if (row.Length > 0) _sounds.Play(row[Mathf.Clamp(step, 0, row.Length - 1)]);
        }
    }
}
