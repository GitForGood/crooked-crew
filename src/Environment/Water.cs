using Godot;
using System;

namespace CrookedCrew.Environment
{
    public partial class Water : Node3D
    {
        public static Water Instance { get; private set; }

        private struct Wave
        {
            public Vector2 Dir;
            public float Amp;
            public float Steepness;
            public float Wavelength;
            public float Speed;

            public Wave(Vector2 dir, float amp, float steepness, float wavelength, float speed)
            {
                Dir = dir.Normalized();
                Amp = amp;
                Steepness = steepness;
                Wavelength = wavelength;
                Speed = speed;
            }
        }

        private readonly Wave[] _waves = new[]
        {
            new Wave(new Vector2(1.0f, 0.0f), 0.5f, 0.25f, 15.0f, 1.8f),
            new Wave(new Vector2(0.6f, 0.8f), 0.25f, 0.2f, 8.0f, 2.5f),
            new Wave(new Vector2(-0.5f, 0.87f), 0.15f, 0.15f, 4.0f, 3.2f)
        };

        public override void _EnterTree()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                GD.PushWarning("Multiple Water instances detected, destroying duplicate.");
                QueueFree();
            }
        }

        public override void _ExitTree()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public float GetWaveHeight(Vector3 globalPosition)
        {
            double time = Time.GetTicksMsec() / 1000.0;
            return GetWaveHeightAt(globalPosition, (float)time);
        }

        public float GetWaveHeightAt(Vector3 globalPosition, float time)
        {
            float height = 0.0f;

            foreach (var wave in _waves)
            {
                float k = 2.0f * (float)Math.PI / wave.Wavelength;
                float dotProduct = wave.Dir.X * globalPosition.X + wave.Dir.Y * globalPosition.Z;
                float theta = k * dotProduct - (wave.Speed * time);
                height += wave.Amp * (float)Math.Sin(theta);
            }

            return GlobalPosition.Y + height;
        }
    }
}
