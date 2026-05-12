using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace multi_project
{
    class Player
    {
        public int x, y;
        public List<Bitmap> run_Imgs;
        public List<Bitmap> climb_Imgs;
        public List<Bitmap> idle_shoot_Imgs;
        public List<Bitmap> run_shoot_Imgs;
        public Bitmap idle;
        public Bitmap slide;
        public Bitmap jump;
        public Bitmap jump_shoot;
        public Bitmap fall;
        public Bitmap fall_shoot;
        public Bitmap climb_shoot;
        public Bitmap wallSlide;
        public Bitmap wallSlide_shoot;
        public int frame;
    }

    class PlayerShoot
    {
        public float x, y;
        public float dx, dy;
    }

    class Bat
    {
        public int x, y;
        public List<Bitmap> imgs;
        public int frame;
        public int frameTimer;
        public int areaRight;
        public int areaLeft;
        public int direction;
        public int hp;
        public bool alive;
    }

    class NormalPlatform
    {
        public int x, y;
        public Bitmap img;
    }

    public partial class Form1 : Form
    {
        Bitmap off;
        Timer tt = new Timer();

        Player player = new Player();

        List<PlayerShoot> playerShoots = new List<PlayerShoot>();
        List<Bitmap> bulletImgs = new List<Bitmap>();

        List<Bat> bats = new List<Bat>();

        List<NormalPlatform> normalPlatforms = new List<NormalPlatform>();

        int frameTimer = 0;

        int shootFrameTimer = 0;
        int shootFrame = 0;

        int bulletFrameTimer = 0;
        int bulletFrame = 0;
        int mouseX = 0;
        int mouseY = 0;

        int scalling = 3;
        int ticks = 4;

        bool spacePressed = false;
        bool rightPressed = false;
        bool leftPressed = false;
        bool downPressed = false;
        bool upPressed = false;
        bool rightMousePressed = false;
        bool leftMousePressed = false;

        bool isMoving = false;
        bool isClimbing = false;
        bool isShooting = false;
        bool justShot = false;

        public Form1()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
            tt.Tick += Tt_Tick;
            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;
            this.MouseDown += Form1_MouseDown;
            this.MouseMove += Form1_MouseMove;
            this.MouseUp += Form1_MouseUp;
            this.Load += Form1_Load;
        }

        private void Tt_Tick(object sender, EventArgs e)
        {
            // --- Player movement ---
            if (rightPressed) player.x += 10;
            if (leftPressed) player.x -= 10;

            // --- Run animation ---
            if (rightPressed || leftPressed)
            {
                frameTimer++;
                if (frameTimer >= ticks)
                {
                    frameTimer = 0;
                    player.frame = (player.frame + 1) % player.run_Imgs.Count;
                }
            }
            else
            {
                player.frame = 0;
                frameTimer = 0;
            }

            // --- Shoot pose animation (right mouse) ---
            if (rightMousePressed)
            {
                shootFrameTimer++;
                if (shootFrameTimer >= ticks)
                {
                    shootFrameTimer = 0;
                    shootFrame = (shootFrame + 1) % player.idle_shoot_Imgs.Count;
                }
                // --- Fire bullet (left click, once per click) ---
                if (leftMousePressed && !justShot)
                {
                    InstantiatePlayerFire();
                    justShot = true;
                }
                if (!leftMousePressed) justShot = false;
            }
            else
            {
                shootFrame = 0;
                shootFrameTimer = 0;
            }

            // --- Move bullets + remove offscreen ---
            for (int i = playerShoots.Count - 1; i >= 0; i--)
            {
                playerShoots[i].x += playerShoots[i].dx;
                playerShoots[i].y += playerShoots[i].dy;

                bool hit = checkPlayerShootHit(playerShoots[i]);

                // remove if offscreen
                if (hit ||
                 playerShoots[i].x > this.Width || playerShoots[i].x < 0 ||
                 playerShoots[i].y > this.Height || playerShoots[i].y < 0)
                {
                    playerShoots.RemoveAt(i);
                }
            }

            // --- Bullet animation ---
            bulletFrameTimer++;
            if (bulletFrameTimer >= 2)
            {
                bulletFrameTimer = 0;
                bulletFrame = (bulletFrame + 1) % bulletImgs.Count;
            }

            // bats moving in their area
            for(int i=0; i<bats.Count; i++)
            {
                Bat bat = bats[i];
                if (bat.x > bat.areaRight) bat.direction = -1;
                if (bat.x < bat.areaLeft) bat.direction = 1;

                bat.x += (5 * bat.direction);

                bat.frameTimer++;
                if (bat.frameTimer >= ticks)
                {
                    bat.frameTimer = 0;
                    bat.frame = (bat.frame + 1) % bat.imgs.Count;
                }
            }


            DrawDubb(this.CreateGraphics());
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.D) { rightPressed = true; isMoving = true; }
            else if (e.KeyCode == Keys.A) { leftPressed = true; isMoving = true; }
        }

        private void Form1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.D) { rightPressed = false; isMoving = false; }
            else if (e.KeyCode == Keys.A) { leftPressed = false; isMoving = false; }
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) rightMousePressed = true;
            else if (e.Button == MouseButtons.Left) leftMousePressed = true;
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            mouseX = e.X;
            mouseY = e.Y;
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) rightMousePressed = false;
            else if (e.Button == MouseButtons.Left) leftMousePressed = false;
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            off = new Bitmap(this.Width, this.Height);
            tt.Interval = 16;
            tt.Start();
            InitializeFirstScene();
            DrawDubb(this.CreateGraphics());
        }

        private void InstantiatePlayerFire()
        {
            PlayerShoot ps = new PlayerShoot();
            ps.x = player.x + (player.idle.Width * scalling); 
            ps.y = player.y + (player.idle.Height * scalling / 3); 

            float diffX = mouseX - ps.x;
            float diffY = mouseY - ps.y;
            float length = MySqrt(diffX * diffX + diffY * diffY);

            float speed = 45f;
            ps.dx = (diffX / length) * speed;  // normalized direction × speed
            ps.dy = (diffY / length) * speed;

            playerShoots.Add(ps);
        }
        private bool checkPlayerShootHit(PlayerShoot playerShoot)
        {
            for (int i = bats.Count - 1; i >= 0; i--) 
            {
                Bat bat = bats[i];
                if (bat.alive)
                {
                    int batW = bat.imgs[0].Width * scalling;
                    int batH = bat.imgs[0].Height * scalling;

                    bool hitX = playerShoot.x >= bat.x && playerShoot.x <= bat.x + batW;
                    bool hitY = playerShoot.y >= bat.y && playerShoot.y <= bat.y + batH;

                    if (hitX && hitY)
                    {
                        bat.hp -= 5;
                        this.Text = "hp " + bat.hp;
                        if (bat.hp <= 0) bat.alive = false;
                        return true;
                    }
                }
            }
            return false;
        }

        private float MySqrt(float n)
        {
            if (n < 0) return 0;
            float x = n;
            for (int i = 0; i < 20; i++) // 20 iterations is more than enough
                x = (x + n / x) / 2f;
            return x;
        }

        private void Jump() { }
        private void Shoot() { }

        private void InitializeFirstScene()
        {
            // player
            player.x = 500;
            player.y = this.Height - 200;
            player.idle = new Bitmap("player_Idle_0.png");

            player.run_Imgs = new List<Bitmap>();
            for (int i = 0; i < 6; i++)
                player.run_Imgs.Add(new Bitmap("player_Run_" + i + ".PNG"));

            player.idle_shoot_Imgs = new List<Bitmap>();
            for (int i = 0; i < 3; i++)
                player.idle_shoot_Imgs.Add(new Bitmap("player_Idle_Shoot_" + i + ".PNG"));

            // bullets
            for (int i = 0; i < 4; i++)
                bulletImgs.Add(new Bitmap("tile00" + i + ".PNG"));

            // bats
            for(int i = 0; i < 1; i++)
            {
                Bat bat = new Bat();
                bat.x = 800;
                bat.y = this.Height - 300;
                bat.imgs = new List<Bitmap>();
                for(int k = 0; k<5; k++)
                {
                    Bitmap img = new Bitmap("bat00" + k + ".PNG");
                    bat.imgs.Add(img);
                }
                bat.areaRight = bat.x + 200;
                bat.areaLeft = bat.x - 200;
                bat.direction = 1;
                bat.hp = 30;
                bat.alive = true;

                bats.Add(bat);
            }

            // platforms
            for (int i = 0; i < 35; i++)
            {
                NormalPlatform p = new NormalPlatform();
                p.img = new Bitmap("tileset-test.png");
                p.x = p.img.Width * scalling * i;
                p.y = this.Height - 85;
                normalPlatforms.Add(p);
            }
        }

        private void DrawDubb(Graphics g)
        {
            Graphics g2 = Graphics.FromImage(off);
            DrawScene(g2);
            g.DrawImage(off, 0, 0);
        }

        private void DrawScene(Graphics g)
        {
            g.Clear(Color.White);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;

            // platforms
            for (int i = 0; i < normalPlatforms.Count; i++)
            {
                NormalPlatform p = normalPlatforms[i];
                g.DrawImage(p.img, p.x, p.y, p.img.Width * scalling, p.img.Height * scalling);
            }

            // player
            Bitmap currentFrame;
            if (rightMousePressed && !isMoving)
                currentFrame = player.idle_shoot_Imgs[shootFrame];
            else if (rightPressed || leftPressed)
                currentFrame = player.run_Imgs[player.frame];
            else
                currentFrame = player.idle;

            g.DrawImage(currentFrame, player.x, player.y, currentFrame.Width * scalling, currentFrame.Height * scalling);

            // bullets
            if (bulletImgs.Count > 0)
            {
                int bw = bulletImgs[0].Width * scalling;
                int bh = bulletImgs[0].Height * scalling;
                for (int i = 0; i < playerShoots.Count; i++)
                    g.DrawImage(bulletImgs[bulletFrame], playerShoots[i].x, playerShoots[i].y, bw, bh);
            }

            // bats
            for (int i = 0; i < bats.Count; i++)
            {
                Bat bat = bats[i];
                if (bat.alive)
                {
                    Bitmap frame = bat.imgs[bat.frame];
                    if (bat.direction == -1)
                        frame.RotateFlip(RotateFlipType.RotateNoneFlipX);

                    g.DrawImage(frame, bat.x, bat.y,
                        bat.imgs[0].Width * scalling,
                        bat.imgs[0].Height * scalling);

                    // flip back so the stored image isn't permanently changed
                    if (bat.direction == -1)
                        frame.RotateFlip(RotateFlipType.RotateNoneFlipX);
                }
            }
        }
    }
}