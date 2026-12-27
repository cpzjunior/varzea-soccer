using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using VarzeaSoccer.Core.Chaos;
using VarzeaSoccer.Rendering;

namespace VarzeaSoccer.Scenes;

/// <summary>
/// Visual feedback only: dust, fireworks, glitter, rising texts and screen shake. Nothing here
/// changes the match, so the option that turns it off cannot change a result.
/// Positions are on the screen.
/// </summary>
public sealed class MatchEffects
{
    private const int MaxParticles = 1100;
    private const float PartySeconds = 3.4f;
    private const float TextSeconds = 1.6f;

    private readonly List<Particle> _particles = new();
    private readonly List<FloatingText> _texts = new();
    private readonly Random _random = new();
    private readonly List<Rocket> _rockets = new();
    private float _shake;
    private float _partyLeft;
    private float _nextRocket;
    private float _nextCracker;
    private float _nextSmoke;
    private (float Left, float Right) _partyArea;
    private Color[] _partyColors = Array.Empty<Color>();

    /// <summary>A bit of something that flies and fades.</summary>
    private sealed class Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Color Color;
        public float Size;
        public float Growth;
        public float Gravity;
        public float Age;
        public float Life;
        public bool Twinkles;
    }

    /// <summary>A firework on its way up.</summary>
    private sealed class Rocket
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float FuseLeft;
    }

    /// <summary>A short text that rises and fades.</summary>
    private sealed record FloatingText(Vector2 Position, string Text, Color Color, float Scale)
    {
        public float Age { get; set; }
    }

    /// <summary>The motion effects option.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Called when a rocket leaves, with its screen X.</summary>
    public Action<float>? RocketLaunched { get; set; }

    /// <summary>Called for every bang, with its screen X.</summary>
    public Action<float>? Exploded { get; set; }

    /// <summary>Current screen shake.</summary>
    public Vector2 ShakeOffset { get; private set; }

    /// <summary>Shows a rising text.</summary>
    /// <param name="position">Where it starts.</param>
    /// <param name="text">Text to show.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Text size.</param>
    public void AddText(Vector2 position, string text, Color color, float scale = 0.7f)
    {
        // Several people may fall at once: each new text climbs over the ones already there.
        while (_texts.Any(other => other.Age < 0.8f && MathF.Abs(other.Position.X - position.X) < 190f && MathF.Abs(other.Position.Y - position.Y) < 24f))
        {
            position.Y -= 25f;
        }

        _texts.Add(new FloatingText(position, text, color, scale));
    }

    /// <summary>Shakes the screen.</summary>
    /// <param name="strength">Pixels of the shake.</param>
    public void Shake(float strength)
    {
        if (Enabled)
        {
            _shake = MathF.Max(_shake, strength);
        }
    }

    /// <summary>A cloud that grows and vanishes.</summary>
    /// <param name="position">Center.</param>
    /// <param name="count">How many puffs.</param>
    public void Dust(Vector2 position, int count)
    {
        for (var i = 0; i < count; i++)
        {
            Add(position, new Vector2(Range(-60f, 60f), Range(-46f, 10f)), new Color(222, 182, 136) * 0.55f, Range(3f, 8f), 20f, 0f, Range(0.3f, 0.8f));
        }
    }

    /// <summary>One puff of dark smoke, from an engine with regrets.</summary>
    /// <param name="position">Where it leaves.</param>
    public void Smoke(Vector2 position) =>
        Add(position, new Vector2(Range(-14f, 14f), Range(-62f, -34f)), new Color(66, 62, 74) * 0.55f, Range(5f, 9f), 17f, 0f, Range(0.9f, 1.5f));

    /// <summary>Pieces that jump and fall: confetti, watermelon, dignity.</summary>
    /// <param name="position">Center.</param>
    /// <param name="colors">Colors to mix.</param>
    /// <param name="count">How many pieces.</param>
    public void Burst(Vector2 position, Color[] colors, int count)
    {
        for (var i = 0; i < count; i++)
        {
            Add(position, new Vector2(Range(-230f, 230f), Range(-380f, -60f)), colors[_random.Next(colors.Length)], Range(4f, 8f), 0f, 560f, Range(0.7f, 1.5f));
        }
    }

    /// <summary>What jumps out of something that falls from the stands.</summary>
    /// <param name="kind">What fell.</param>
    /// <param name="position">Where.</param>
    public void Land(FlyingKind kind, Vector2 position)
    {
        var (colors, count) = kind switch
        {
            FlyingKind.Popcorn => (new[] { new Color(255, 244, 208), new Color(255, 217, 112) }, 34),
            FlyingKind.Cup => (new[] { new Color(240, 184, 60), new Color(255, 248, 228) }, 22),
            FlyingKind.Hen => (new[] { new Color(253, 246, 238), Color.White }, 14),
            FlyingKind.PaperRoll => (new[] { Color.White, new Color(225, 222, 238) }, 10),
            _ => (Array.Empty<Color>(), 0),
        };
        if (count > 0)
        {
            Burst(position, colors, count);
        }

        Dust(position, 5);
    }

    /// <summary>
    /// The party of the fans who scored: rockets, firecrackers, colored smoke and glitter, all of
    /// it on their half of the stands.
    /// </summary>
    /// <param name="left">Left edge of their half.</param>
    /// <param name="right">Right edge of their half.</param>
    /// <param name="colors">Colors of the team, and the gold of the glitter.</param>
    public void StartParty(float left, float right, Color[] colors)
    {
        _partyLeft = PartySeconds;
        _partyArea = (left, right);
        _partyColors = colors;
        _nextRocket = 0f;
        _nextCracker = 0.2f;
        _nextSmoke = 0f;
    }

    /// <summary>Ends the party: the next kickoff needs a clear view.</summary>
    public void StopParty() => _partyLeft = 0f;

    /// <summary>Ages everything.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var particle in _particles)
        {
            particle.Age += deltaSeconds;
            particle.Velocity += new Vector2(0f, particle.Gravity * deltaSeconds);
            particle.Position += particle.Velocity * deltaSeconds;
            particle.Size += particle.Growth * deltaSeconds;
        }

        UpdateParty(deltaSeconds);
        _particles.RemoveAll(particle => particle.Age >= particle.Life);
        foreach (var text in _texts)
        {
            text.Age += deltaSeconds;
        }

        _texts.RemoveAll(text => text.Age >= TextSeconds);
        _shake = MathF.Max(0f, _shake - 24f * deltaSeconds);
        ShakeOffset = _shake > 0f ? new Vector2(Range(-_shake, _shake), Range(-_shake, _shake)) : Vector2.Zero;
    }

    /// <summary>Draws the particles.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawParticles(Renderer renderer)
    {
        foreach (var particle in _particles)
        {
            var life = 1f - particle.Age / particle.Life;
            if (particle.Twinkles)
            {
                // Glitter turns while it falls: it is only seen when it faces the light.
                var shine = MathF.Abs(MathF.Sin(particle.Age * 11f + particle.Size * 7f));
                renderer.FillRotatedRect(particle.Position, particle.Size, particle.Size * (0.25f + shine), Color.Lerp(particle.Color, Color.White, shine * 0.6f) * MathF.Min(1f, life * 3f), particle.Age * 5f);
            }
            else if (particle.Growth > 0f)
            {
                renderer.FillCircle(particle.Position, particle.Size, particle.Color * life);
            }
            else
            {
                renderer.FillRotatedRect(particle.Position, particle.Size, particle.Size, particle.Color * MathF.Min(1f, life * 2f), particle.Age * 9f);
            }
        }
    }

    /// <summary>Draws the rockets that are still climbing.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawRockets(Renderer renderer)
    {
        foreach (var rocket in _rockets)
        {
            renderer.DrawLine(rocket.Position, rocket.Position - rocket.Velocity * 0.05f, new Color(255, 190, 90), 3f);
            renderer.FillCircle(rocket.Position, 3f, Color.White);
        }
    }

    /// <summary>Draws the rising texts, always inside the screen.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawTexts(Renderer renderer)
    {
        foreach (var text in _texts)
        {
            var life = MathF.Min(1f, 2f * (1f - text.Age / TextSeconds));
            var position = text.Position - new Vector2(0f, 56f + text.Age * 30f);
            var half = renderer.MeasureWidth(renderer.UiFont, text.Text, text.Scale) / 2f + 8f;
            position.X = Math.Clamp(position.X, half, renderer.Width - half);
            renderer.DrawText(renderer.UiFont, text.Text, position + new Vector2(2f, 2f), Color.Black * 0.75f * life, TextAlign.Center, text.Scale);
            renderer.DrawText(renderer.UiFont, text.Text, position, text.Color * life, TextAlign.Center, text.Scale);
        }
    }

    /// <summary>Launches and explodes whatever the party still has.</summary>
    private void UpdateParty(float deltaSeconds)
    {
        foreach (var rocket in _rockets)
        {
            rocket.FuseLeft -= deltaSeconds;
            rocket.Position += rocket.Velocity * deltaSeconds;
            rocket.Velocity *= MathF.Exp(-0.9f * deltaSeconds);
            Add(rocket.Position, new Vector2(Range(-12f, 12f), Range(10f, 50f)), new Color(255, 170, 70), 3f, 0f, 60f, 0.35f);
            if (rocket.FuseLeft <= 0f)
            {
                Explode(rocket.Position);
            }
        }

        _rockets.RemoveAll(rocket => rocket.FuseLeft <= 0f);
        if (_partyLeft <= 0f || !Enabled)
        {
            return;
        }

        _partyLeft -= deltaSeconds;
        _nextRocket -= deltaSeconds;
        _nextCracker -= deltaSeconds;
        _nextSmoke -= deltaSeconds;
        var (left, right) = _partyArea;

        if (_nextRocket <= 0f && _partyLeft > 0.7f)
        {
            _nextRocket = Range(0.16f, 0.38f);
            var start = new Vector2(Range(left + 40f, right - 40f), 652f);
            _rockets.Add(new Rocket { Position = start, Velocity = new Vector2(Range(-50f, 50f), Range(-820f, -640f)), FuseLeft = Range(0.55f, 0.8f) });
            RocketLaunched?.Invoke(start.X);
        }

        if (_nextCracker <= 0f)
        {
            // Firecrackers go off in strings, close to the ground.
            _nextCracker = Range(0.05f, 0.16f);
            var place = new Vector2(Range(left + 20f, right - 20f), _random.Next(2) == 0 ? Range(96f, 118f) : Range(650f, 678f));
            Add(place, Vector2.Zero, new Color(255, 246, 200), 5f, 90f, 0f, 0.12f);
            Add(place, new Vector2(0f, -30f), new Color(190, 186, 180) * 0.6f, 4f, 24f, 0f, 0.7f);
            Exploded?.Invoke(place.X);
        }

        if (_nextSmoke <= 0f)
        {
            _nextSmoke = 0.05f;
            var place = new Vector2(Range(left + 10f, right - 10f), _random.Next(3) == 0 ? 116f : 668f);
            Add(place, new Vector2(Range(-20f, 20f), Range(-75f, -35f)), _partyColors[0] * 0.42f, Range(8f, 16f), 30f, 0f, Range(1f, 1.7f));
        }

        for (var i = 0; i < 4; i++)
        {
            AddGlitter(new Vector2(Range(left, right), Range(-10f, 60f)), new Vector2(Range(-30f, 30f), Range(60f, 150f)), Range(1.8f, 3f));
        }
    }

    /// <summary>A round burst with a shower of glitter.</summary>
    private void Explode(Vector2 center)
    {
        var color = _partyColors[_random.Next(_partyColors.Length)];
        Add(center, Vector2.Zero, new Color(255, 250, 225), 14f, 230f, 0f, 0.14f);
        for (var i = 0; i < 34; i++)
        {
            var angle = MathF.Tau * i / 34f;
            var speed = i % 2 == 0 ? 235f : 150f;
            Add(center, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed * Range(0.85f, 1.1f), i % 3 == 0 ? Color.White : color, Range(4f, 7f), 0f, 170f, Range(0.7f, 1.2f));
        }

        for (var i = 0; i < 12; i++)
        {
            AddGlitter(center, new Vector2(Range(-110f, 110f), Range(-60f, 90f)), Range(1.2f, 2f));
        }

        Exploded?.Invoke(center.X);
    }

    /// <summary>A shiny flake that falls slowly.</summary>
    private void AddGlitter(Vector2 position, Vector2 velocity, float life)
    {
        var count = _particles.Count;
        Add(position, velocity, _partyColors[_random.Next(_partyColors.Length)], Range(4f, 8f), 0f, 25f, life);
        if (_particles.Count > count)
        {
            _particles[^1].Twinkles = true;
        }
    }

    /// <summary>Adds a particle, unless there are too many or the option is off.</summary>
    private void Add(Vector2 position, Vector2 velocity, Color color, float size, float growth, float gravity, float life)
    {
        if (Enabled && _particles.Count < MaxParticles)
        {
            _particles.Add(new Particle
            {
                Position = position, Velocity = velocity, Color = color, Size = size, Growth = growth, Gravity = gravity, Life = life,
            });
        }
    }

    /// <summary>Random number in a range.</summary>
    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
}
