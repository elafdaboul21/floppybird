using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace FloppyBird
{
    public partial class Form1 : Form
    {
        private struct PipePair
        {
            public RectangleF Top;
            public RectangleF Bottom;
        }

        private List<PipePair> pipes = new List<PipePair>();
        private Random random = new Random();

        private RectangleF bird;
        private float birdVelocity = 0f;
        private float gravity = 0.55f;
        private float flapImpulse = -7.2f;
        private int pipeSpeed = 3;
        private int gapSize = 140;
        private int score = 0;
        private bool isGameRunning = false;
        private bool wantFlap = false;

        private sealed class Cloud
        {
            public RectangleF Rect;
            public float Speed;
        }
        private List<Cloud> clouds = new List<Cloud>();
        private int cloudSpawnCooldownMs = 0;

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.UserPaint, true);
            ResetGame();
        }

        private void ResetGame()
        {
            float bw = 26f, bh = 26f;
            bird = new RectangleF(80, this.ClientSize.Height / 2f - bh / 2f, bw, bh);
            birdVelocity = 0f;

            pipes.Clear();
            score = 0;

            int x = this.ClientSize.Width + 120;
            for (int i = 0; i < 3; i++)
            {
                SpawnPipe(x);
                x += 180;
            }

            clouds.Clear();
            cloudSpawnCooldownMs = 0;
            for (int i = 0; i < 3; i++)
            {
                SpawnCloud(random.Next(0, Math.Max(100, this.ClientSize.Width)),
                           random.Next(20, Math.Max(60, this.ClientSize.Height / 3)));
            }

            isGameRunning = true;
            wantFlap = false;
            gameTimer.Start();
            this.Invalidate();
        }

        private void SpawnPipe(int startX)
        {
            int marginTop = 40;
            int marginBottom = 80;
            int usableHeight = Math.Max(100, this.ClientSize.Height - marginTop - marginBottom - gapSize);
            int topHeight = random.Next(marginTop, marginTop + usableHeight);

            RectangleF top = new RectangleF(startX, 0, 50, topHeight);
            RectangleF bottom = new RectangleF(startX, topHeight + gapSize, 50, this.ClientSize.Height - (topHeight + gapSize));

            pipes.Add(new PipePair { Top = top, Bottom = bottom });
        }

        private void SpawnCloud(int startX, int y)
        {
            float w = random.Next(45, 95);
            float h = random.Next(20, 35);
            float speed = (float)(1.0 + random.NextDouble() * 0.8);
            clouds.Add(new Cloud
            {
                Rect = new RectangleF(startX, y, w, h),
                Speed = speed
            });
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                if (!isGameRunning)
                {
                    ResetGame();
                    return;
                }
                wantFlap = true;
            }
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (!isGameRunning)
            {
                ResetGame();
                return;
            }
            wantFlap = true;
        }

        private void gameTimer_Tick(object sender, EventArgs e)
        {
            if (!isGameRunning) return;

            if (wantFlap)
            {
                birdVelocity = flapImpulse;
                wantFlap = false;
            }

            birdVelocity += gravity;
            bird.Y += birdVelocity;

            for (int i = 0; i < pipes.Count; i++)
            {
                PipePair p = pipes[i];
                p.Top = new RectangleF(p.Top.X - pipeSpeed, p.Top.Y, p.Top.Width, p.Top.Height);
                p.Bottom = new RectangleF(p.Bottom.X - pipeSpeed, p.Bottom.Y, p.Bottom.Width, p.Bottom.Height);
                pipes[i] = p;
            }

            List<PipePair> toRemove = new List<PipePair>();
            foreach (PipePair p in pipes)
            {
                if (p.Top.Right < -60) toRemove.Add(p);
            }
            foreach (PipePair p in toRemove) pipes.Remove(p);

            if (pipes.Count < 3)
            {
                int rightmost = (pipes.Count == 0)
                    ? this.ClientSize.Width + 140
                    : (int)pipes.Max(pp => pp.Top.Right);
                SpawnPipe(rightmost + 180);
            }

            foreach (PipePair p in pipes)
            {
                float centerX = p.Top.X + p.Top.Width / 2f;
                if (centerX < bird.X && centerX >= bird.X - pipeSpeed - 0.5f)
                {
                    score++;
                }
            }

            cloudSpawnCooldownMs += gameTimer.Interval;
            if (cloudSpawnCooldownMs >= 2200)
            {
                cloudSpawnCooldownMs = 0;
                SpawnCloud(this.ClientSize.Width + random.Next(20, 120),
                           random.Next(15, Math.Max(60, this.ClientSize.Height / 3)));
            }
            for (int i = 0; i < clouds.Count; i++)
            {
                Cloud c = clouds[i];
                c.Rect = new RectangleF(c.Rect.X - c.Speed, c.Rect.Y, c.Rect.Width, c.Rect.Height);
                clouds[i] = c;
            }
            clouds.RemoveAll(c => c.Rect.Right < -50);

            int groundH = 20;
            if (bird.Top < 0 || bird.Bottom > this.ClientSize.Height - groundH)
            {
                GameOver();
            }
            else
            {
                Rectangle birdRect = Rectangle.Round(bird);
                foreach (PipePair p in pipes)
                {
                    if (birdRect.IntersectsWith(Rectangle.Round(p.Top)) ||
                        birdRect.IntersectsWith(Rectangle.Round(p.Bottom)))
                    {
                        GameOver();
                        break;
                    }
                }
            }

            this.Invalidate();
        }

        private void GameOver()
        {
            isGameRunning = false;
            gameTimer.Stop();
            this.Invalidate();
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (LinearGradientBrush sky = new LinearGradientBrush(
                this.ClientRectangle,
                Color.FromArgb(255, 120, 170, 255),
                Color.FromArgb(255, 170, 210, 255),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(sky, this.ClientRectangle);
            }

            using (SolidBrush cloudBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                foreach (Cloud c in clouds)
                {
                    RectangleF r = c.Rect;
                    g.FillEllipse(cloudBrush, r);
                    g.FillEllipse(cloudBrush, new RectangleF(r.X + r.Width * 0.25f, r.Y - r.Height * 0.25f, r.Width * 0.7f, r.Height * 0.9f));
                    g.FillEllipse(cloudBrush, new RectangleF(r.X + r.Width * 0.55f, r.Y + r.Height * 0.05f, r.Width * 0.6f, r.Height * 0.8f));
                }
            }

            using (SolidBrush pipeBrush = new SolidBrush(Color.FromArgb(60, 160, 80)))
            using (SolidBrush pipeHiBrush = new SolidBrush(Color.FromArgb(90, 210, 120)))
            {
                foreach (PipePair p in pipes)
                {
                    g.FillRectangle(pipeBrush, p.Top);
                    g.FillRectangle(pipeBrush, p.Bottom);

                    RectangleF hiTop = new RectangleF(p.Top.X + 4, p.Top.Y, Math.Max(6, p.Top.Width * 0.15f), p.Top.Height);
                    RectangleF hiBottom = new RectangleF(p.Bottom.X + 4, p.Bottom.Y, Math.Max(6, p.Bottom.Width * 0.15f), p.Bottom.Height);
                    g.FillRectangle(pipeHiBrush, hiTop);
                    g.FillRectangle(pipeHiBrush, hiBottom);
                }
            }

            RectangleF birdRect = bird;
            using (SolidBrush birdBody = new SolidBrush(Color.Orange))
            using (SolidBrush birdWing = new SolidBrush(Color.FromArgb(230, 200, 120)))
            using (SolidBrush eyeBrush = new SolidBrush(Color.White))
            using (SolidBrush pupilBrush = new SolidBrush(Color.Black))
            using (SolidBrush beakBrush = new SolidBrush(Color.Goldenrod))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                g.FillEllipse(birdBody, birdRect);

                RectangleF wing = new RectangleF(
                    birdRect.X + birdRect.Width * 0.15f,
                    birdRect.Y + birdRect.Height * 0.35f,
                    birdRect.Width * 0.55f,
                    birdRect.Height * 0.45f);
                g.FillEllipse(birdWing, wing);

                RectangleF eyeRect = new RectangleF(birdRect.Right - 12, birdRect.Top + 6, 8, 8);
                g.FillEllipse(eyeBrush, eyeRect);
                RectangleF pupilRect = new RectangleF(eyeRect.Left + 3, eyeRect.Top + 3, 3, 3);
                g.FillEllipse(pupilBrush, pupilRect);

                PointF[] beak = new PointF[]
                {
                    new PointF(birdRect.Right - 2, birdRect.Top + birdRect.Height * 0.45f),
                    new PointF(birdRect.Right + 8,   birdRect.Top + birdRect.Height * 0.5f),
                    new PointF(birdRect.Right - 2, birdRect.Top + birdRect.Height * 0.55f),
                };
                g.FillPolygon(beakBrush, beak);

                int groundH = 20;
                using (SolidBrush dirtBrush = new SolidBrush(Color.FromArgb(180, 140, 90)))
                using (SolidBrush groundBrush = new SolidBrush(Color.ForestGreen))
                {
                    g.FillRectangle(dirtBrush, 0, this.ClientSize.Height - groundH - 6, this.ClientSize.Width, 6);
                    g.FillRectangle(groundBrush, 0, this.ClientSize.Height - groundH, this.ClientSize.Width, groundH);
                }

                string scoreText = "Score: " + score.ToString();
                PointF scorePos = new PointF(10, 10);
                g.DrawString(scoreText, this.Font, shadowBrush, new PointF(scorePos.X + 2, scorePos.Y + 2));
                g.DrawString(scoreText, this.Font, textBrush, scorePos);

                if (!isGameRunning)
                {
                    using (SolidBrush overlay = new SolidBrush(Color.FromArgb(160, Color.Black)))
                    {
                        g.FillRectangle(overlay, this.ClientRectangle);
                    }
                    StringFormat format = new StringFormat();
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    g.DrawString("Game Over - Click or Press Space to Restart", this.Font, textBrush, this.ClientRectangle, format);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            this.Invalidate();
        }
    }
}
