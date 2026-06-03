using Raylib_cs;
using System.Numerics;
using System.Collections.Generic;
using AxiomForge.Scripting;

namespace AxiomForge
{
    // ==================== AABB STRUCTURE ====================
    public struct AABB
    {
        public Vector3 Min, Max;
        public AABB(Vector3 min, Vector3 max) { Min = min; Max = max; }
        public Vector3 Center => (Min + Max) / 2;
        public Vector3 Size => Max - Min;
        public Vector3 HalfSize => Size / 2;
        public bool Intersects(AABB other) =>
            Min.X <= other.Max.X && Max.X >= other.Min.X &&
            Min.Y <= other.Max.Y && Max.Y >= other.Min.Y &&
            Min.Z <= other.Max.Z && Max.Z >= other.Min.Z;
    }

    // ==================== PHYSICS BODY ====================
    public class PhysicsBody
    {
        public AABB Bounds;
        public Vector3 Position, Velocity;
        public bool IsStatic;

        public PhysicsBody(Vector3 position, Vector3 size, bool isStatic = false)
        {
            Position = position;
            Bounds = new AABB(position - size / 2, position + size / 2);
            IsStatic = isStatic;
            Velocity = Vector3.Zero;
        }

        public void UpdateBounds()
        {
            Vector3 half = Bounds.HalfSize;
            Bounds = new AABB(Position - half, Position + half);
        }

        public void Update(float dt)
        {
            if (IsStatic) return;
            Position += Velocity * dt;
            UpdateBounds();
        }
    }

    // ==================== COLLISION SHAPES ====================
    public enum CollisionShapeType
    {
        Box,
        Sphere,
        Cylinder
    }

    public abstract class CollisionShape
    {
        public CollisionShapeType ShapeType { get; protected set; }
        public abstract bool Intersects(AABB bounds);
        public abstract AABB GetBoundingBox(Vector3 position);
    }

    public class BoxCollisionShape : CollisionShape
    {
        public Vector3 Size { get; set; }

        public BoxCollisionShape(Vector3 size)
        {
            ShapeType = CollisionShapeType.Box;
            Size = size;
        }

        public override bool Intersects(AABB bounds)
        {
            AABB shapeBounds = GetBoundingBox(Vector3.Zero);
            return bounds.Intersects(shapeBounds);
        }

        public override AABB GetBoundingBox(Vector3 position)
        {
            return new AABB(position - Size / 2, position + Size / 2);
        }
    }

    public class SphereCollisionShape : CollisionShape
    {
        public float Radius { get; set; }

        public SphereCollisionShape(float radius)
        {
            ShapeType = CollisionShapeType.Sphere;
            Radius = radius;
        }

        public override bool Intersects(AABB bounds)
        {
            AABB sphereBounds = GetBoundingBox(Vector3.Zero);
            return bounds.Intersects(sphereBounds);
        }

        public override AABB GetBoundingBox(Vector3 position)
        {
            Vector3 size = new Vector3(Radius * 2, Radius * 2, Radius * 2);
            return new AABB(position - size / 2, position + size / 2);
        }
    }

    // ==================== PART CLASS ====================
    public class Part
    {
        public string Name { get; set; }
        public Vector3 Position { get; set; }
        public Vector3 Rotation { get; set; }
        public CollisionShape CollisionShape { get; set; }
        public Color Color { get; set; }
        public bool IsVisible { get; set; } = true;
        public bool CanCollide { get; set; } = true;

        public Part(string name, Vector3 position, CollisionShape collisionShape, Color color)
        {
            Name = name;
            Position = position;
            CollisionShape = collisionShape;
            Color = color;
            Rotation = Vector3.Zero;
        }

        public AABB GetBounds()
        {
            return CollisionShape.GetBoundingBox(Position);
        }

        public bool CollidesWith(Part other)
        {
            if (!CanCollide || !other.CanCollide) return false;
            return GetBounds().Intersects(other.GetBounds());
        }

        public void Draw()
        {
            if (!IsVisible) return;

            switch (CollisionShape.ShapeType)
            {
                case CollisionShapeType.Box:
                    var boxShape = (BoxCollisionShape)CollisionShape;
                    Raylib.DrawCubeV(Position, boxShape.Size, Color);
                    Raylib.DrawCubeWiresV(Position, boxShape.Size, Color.Black);
                    break;

                case CollisionShapeType.Sphere:
                    var sphereShape = (SphereCollisionShape)CollisionShape;
                    Raylib.DrawSphere(Position, sphereShape.Radius, Color);
                    Raylib.DrawSphereWires(Position, sphereShape.Radius, 16, 16, Color.Black);
                    break;
            }
        }
    }

    // ==================== COLLISION MANAGER ====================
    public class CollisionManager
    {
        private List<Part> parts = new List<Part>();
        private List<(Part, Part)> activeCollisions = new List<(Part, Part)>();

        public void AddPart(Part part) => parts.Add(part);
        public void RemovePart(Part part) => parts.Remove(part);
        public List<Part> GetAllParts() => parts;

        public void Update()
        {
            activeCollisions.Clear();

            for (int i = 0; i < parts.Count; i++)
            {
                for (int j = i + 1; j < parts.Count; j++)
                {
                    if (parts[i].CollidesWith(parts[j]))
                    {
                        activeCollisions.Add((parts[i], parts[j]));
                        OnCollision(parts[i], parts[j]);
                    }
                }
            }
        }

        private void OnCollision(Part a, Part b)
        {
            a.Color = Color.Red;
            b.Color = Color.Red;
        }

        public void ResetColors()
        {
            foreach (var part in parts)
            {
                if (part.Color.Equals(Color.Red))
                {
                    part.Color = Color.Blue;
                }
            }
        }

        public bool IsCollidingWithAny(Part part)
        {
            foreach (var other in parts)
            {
                if (other != part && part.CollidesWith(other))
                    return true;
            }
            return false;
        }
    }

    // ==================== PLAYER CLASS ====================
    public class Player : PhysicsBody
    {
        public bool IsAnchored { get; set; } = false;
        public int WalkSpeed { get; set; } = 12;
        public int Height { get; set; } = 2;
        public bool CanRespawn { get; set; } = true;
        public int JumpPower { get; set; } = 9;

        public long UserId { get; private set; }
        public string UserName { get; private set; }
        public string DisplayName { get; set; }

        public new Vector3 Position
        {
            get => base.Position;
            set
            {
                base.Position = value;
                UpdateBounds();
            }
        }
        public Vector3 Rotation { get; set; }
        public new Vector3 Velocity
        {
            get => base.Velocity;
            set => base.Velocity = value;
        }

        public int Health { get; set; }
        public int MaxHealth { get; set; }
        public Part PlayerPart { get; set; }

        public Player(Vector3 position, Vector3 size, long userId, string userName, string displayName)
            : base(position, size)
        {
            UserId = userId;
            UserName = userName;
            DisplayName = displayName;
            Health = 100;
            MaxHealth = 100;
            Rotation = Vector3.Zero;
            Velocity = Vector3.Zero;
        }

        public void UpdateSize()
        {
            Vector3 newSize = new Vector3(Bounds.Size.X, Height, Bounds.Size.Z);
            Bounds = new AABB(Position - newSize / 2, Position + newSize / 2);
        }

        public void TakeDamage(int amount)
        {
            Health = Math.Max(0, Health - amount);
            if (Health <= 0 && CanRespawn)
            {
                Respawn();
            }
        }

        public void Heal(int amount)
        {
            Health = Math.Min(MaxHealth, Health + amount);
        }

        public void Respawn()
        {
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            Health = MaxHealth;
        }

        public bool CollidesWithParts(CollisionManager collisionManager)
        {
            if (PlayerPart == null) return false;
            foreach (var part in collisionManager.GetAllParts())
            {
                if (PlayerPart.CollidesWith(part))
                    return true;
            }
            return false;
        }
    }

    // ==================== MAIN PROGRAM ====================
    class Program
    {
        static void Main()
        {
            Raylib.InitWindow(1280, 720, "AxiomForge");
            Raylib.SetTargetFPS(60);

            PhysicsBody ground = new PhysicsBody(new Vector3(0, -0.5f, 0), new Vector3(50, 1, 50), true);

            Player player = new Player(
                new Vector3(0, 5, 0),
                new Vector3(1, 2, 1),
                userId: 1001,
                userName: "PlayerOne",
                displayName: "Adventurer"
            );

            BoxCollisionShape playerCollision = new BoxCollisionShape(new Vector3(1, 2, 1));
            Part playerPart = new Part("Player", player.Position, playerCollision, Color.Green);
            player.PlayerPart = playerPart;

            CollisionManager collisionManager = new CollisionManager();
            Random rand = new Random();

            // Box parts (collidable)
            for (int i = -5; i <= 5; i++)
            {
                for (int j = -5; j <= 5; j++)
                {
                    if (Math.Abs(i) < 2 && Math.Abs(j) < 2) continue;
                    if (rand.NextDouble() > 0.7) continue;

                    Vector3 pos = new Vector3(i * 2.5f, 0.5f, j * 2.5f);
                    BoxCollisionShape boxShape = new BoxCollisionShape(new Vector3(1.5f, 1, 1.5f));
                    Part boxPart = new Part($"Box_{i}_{j}", pos, boxShape, Color.Blue);
                    collisionManager.AddPart(boxPart);
                }
            }

            // Sphere parts (DECORATIVE - no collision)
            for (int i = -3; i <= 3; i++)
            {
                for (int j = -3; j <= 3; j++)
                {
                    if (rand.NextDouble() > 0.8) continue;

                    Vector3 pos = new Vector3(i * 3f, 1.5f, j * 3f);
                    SphereCollisionShape sphereShape = new SphereCollisionShape(0.8f);
                    Part spherePart = new Part($"Sphere_{i}_{j}", pos, sphereShape, Color.Orange);
                    spherePart.CanCollide = false;
                    collisionManager.AddPart(spherePart);
                }
            }

            Vector3 cameraOffset = new Vector3(5, 3, 5);
            Camera3D camera = new Camera3D();
            camera.Up = new Vector3(0, 1, 0);
            camera.FovY = 60;
            camera.Projection = CameraProjection.Perspective;

            Color skyBlue = new Color(135, 206, 235, 255);
            Color grassGreen = new Color(76, 153, 0, 255);
            Color borderBrown = new Color(160, 82, 45, 255);
            Color black = new Color(0, 0, 0, 255);

            float gravity = -25f;
            float lastTime = (float)DateTime.Now.TimeOfDay.TotalSeconds;
            float resetTimer = 0;

            // ========== INITIALIZE SCRIPTING (ONCE, OUTSIDE THE LOOP) ==========
            using var scriptManager = new ScriptManager();
            scriptManager.InitializeUI();
            scriptManager.RegisterPlayer(player);

            // Load scripts for parts
            Directory.CreateDirectory("Scripts");

            // Create a test script file if it doesn't exist
            string testScriptPath = "Scripts/Test.lua";
            if (!File.Exists(testScriptPath))
            {
                Directory.CreateDirectory("Scripts");
                File.WriteAllText(testScriptPath, @"
-- Test script for AxiomForge
local time = 0

function OnStart()
    print('=== TEST SCRIPT STARTED ===')
    print('Player name: ' .. Player.UserName())
    print('Player health: ' .. Player.Health())
    print('Walk speed: ' .. Player.WalkSpeed())
end

function OnUpdate()
    time = time + dt
    
    -- Print every 5 seconds
    if time >= 5 then
        time = 0
        local pos = Player.Position()
        print('Position: X=' .. string.format('%.1f', pos.X) .. 
              ' Y=' .. string.format('%.1f', pos.Y) .. 
              ' Z=' .. string.format('%.1f', pos.Z))
        print('Health: ' .. Player.Health())
    end
end
");
                Console.WriteLine("Created example script at Scripts/Test.lua");
            }

            // Load all Lua scripts from Scripts folder
            foreach (var file in Directory.GetFiles("Scripts", "*.lua"))
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                if (fileName == "Test")
                {
                    scriptManager.RegisterGlobalScript(file, fileName);
                }
                else
                {
                    // Try to find matching part
                    var matchingPart = collisionManager.GetAllParts().Find(p => p.Name == fileName);
                    if (matchingPart != null)
                    {
                        scriptManager.RegisterPartScript(matchingPart, file);
                    }
                    else
                    {
                        scriptManager.RegisterGlobalScript(file, fileName);
                    }
                }
            }

            while (!Raylib.WindowShouldClose())
            {
                float now = (float)DateTime.Now.TimeOfDay.TotalSeconds;
                float dt = now - lastTime;
                lastTime = now;
                if (dt > 0.033f) dt = 0.033f;
                resetTimer += dt;

                if (resetTimer > 2f)
                {
                    collisionManager.ResetColors();
                    resetTimer = 0;
                }

                playerPart.Position = player.Position;

                if (Raylib.IsMouseButtonDown(MouseButton.Right))
                {
                    Vector2 delta = Raylib.GetMouseDelta();
                    float yaw = delta.X * 0.008f;
                    float pitch = delta.Y * 0.008f;

                    float radius = cameraOffset.Length();
                    float currentYaw = (float)Math.Atan2(cameraOffset.X, cameraOffset.Z);
                    float currentPitch = (float)Math.Asin(cameraOffset.Y / radius);
                    float newYaw = currentYaw - yaw;
                    float newPitch = currentPitch + pitch;
                    newPitch = Math.Clamp(newPitch, -0.8f, 1.0f);

                    float x = radius * (float)Math.Sin(newYaw) * (float)Math.Cos(newPitch);
                    float y = radius * (float)Math.Sin(newPitch);
                    float z = radius * (float)Math.Cos(newYaw) * (float)Math.Cos(newPitch);
                    cameraOffset = new Vector3(x, y, z);
                }

                if (!player.IsAnchored)
                {
                    Vector3 oldPosition = player.Position;
                    player.Velocity += new Vector3(0, gravity * dt, 0);

                    Vector3 move = Vector3.Zero;
                    Vector3 cameraForward = Vector3.Normalize(camera.Target - camera.Position);
                    cameraForward.Y = 0;
                    if (cameraForward.Length() < 0.01f) cameraForward = Vector3.UnitZ;
                    cameraForward = Vector3.Normalize(cameraForward);
                    Vector3 cameraRight = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, cameraForward));

                    if (Raylib.IsKeyDown(KeyboardKey.W)) move += cameraForward;
                    if (Raylib.IsKeyDown(KeyboardKey.S)) move -= cameraForward;
                    if (Raylib.IsKeyDown(KeyboardKey.D)) move += cameraRight;
                    if (Raylib.IsKeyDown(KeyboardKey.A)) move -= cameraRight;

                    if (move.Length() > 0) move = Vector3.Normalize(move);
                    Vector3 horizVel = move * player.WalkSpeed;
                    player.Velocity = new Vector3(horizVel.X, player.Velocity.Y, horizVel.Z);

                    bool grounded = player.Position.Y <= 1.1f && player.Velocity.Y <= 0.1f;
                    if (Raylib.IsKeyPressed(KeyboardKey.Space) && grounded)
                    {
                        player.Velocity = new Vector3(player.Velocity.X, player.JumpPower, player.Velocity.Z);
                    }

                    player.Update(dt);
                    ground.Update(dt);

                    if (player.Bounds.Intersects(ground.Bounds))
                    {
                        player.Position = new Vector3(player.Position.X, ground.Position.Y + ground.Bounds.HalfSize.Y + player.Bounds.HalfSize.Y, player.Position.Z);
                        player.Velocity = new Vector3(player.Velocity.X, 0, player.Velocity.Z);
                        player.UpdateBounds();
                    }

                    playerPart.Position = player.Position;

                    // SLIDING COLLISION RESPONSE
                    foreach (var part in collisionManager.GetAllParts())
                    {
                        if (!part.CanCollide) continue;

                        if (playerPart.CollidesWith(part))
                        {
                            AABB playerBounds = playerPart.GetBounds();
                            AABB partBounds = part.GetBounds();

                            float overlapX = Math.Min(playerBounds.Max.X - partBounds.Min.X, partBounds.Max.X - playerBounds.Min.X);
                            float overlapY = Math.Min(playerBounds.Max.Y - partBounds.Min.Y, partBounds.Max.Y - playerBounds.Min.Y);
                            float overlapZ = Math.Min(playerBounds.Max.Z - partBounds.Min.Z, partBounds.Max.Z - playerBounds.Min.Z);

                            if (overlapX <= overlapY && overlapX <= overlapZ)
                            {
                                float sign = Math.Sign(player.Position.X - part.Position.X);
                                player.Position = new Vector3(part.Position.X + sign * (partBounds.HalfSize.X + playerBounds.HalfSize.X), player.Position.Y, player.Position.Z);
                                player.Velocity = new Vector3(0, player.Velocity.Y, player.Velocity.Z);
                            }
                            else if (overlapY <= overlapX && overlapY <= overlapZ)
                            {
                                float sign = Math.Sign(player.Position.Y - part.Position.Y);
                                player.Position = new Vector3(player.Position.X, part.Position.Y + sign * (partBounds.HalfSize.Y + playerBounds.HalfSize.Y), player.Position.Z);
                                if (sign > 0) player.Velocity = new Vector3(player.Velocity.X, 0, player.Velocity.Z);
                            }
                            else
                            {
                                float sign = Math.Sign(player.Position.Z - part.Position.Z);
                                player.Position = new Vector3(player.Position.X, player.Position.Y, part.Position.Z + sign * (partBounds.HalfSize.Z + playerBounds.HalfSize.Z));
                                player.Velocity = new Vector3(player.Velocity.X, player.Velocity.Y, 0);
                            }

                            player.UpdateBounds();
                            playerPart.Position = player.Position;
                        }
                    }
                }
                else
                {
                    player.Velocity = Vector3.Zero;
                }

                collisionManager.Update();

                if (player.CanRespawn && player.Position.Y < -10f)
                {
                    player.Respawn();
                }

                float limit = 24f;
                player.Position = new Vector3(
                    Math.Clamp(player.Position.X, -limit, limit),
                    player.Position.Y,
                    Math.Clamp(player.Position.Z, -limit, limit)
                );
                player.UpdateBounds();

                camera.Target = player.Position;
                camera.Position = player.Position + cameraOffset;


                scriptManager.Update(dt);


                Raylib.BeginDrawing();
                Raylib.ClearBackground(skyBlue);
                Raylib.BeginMode3D(camera);

                Raylib.DrawCubeV(ground.Position, ground.Bounds.Size, grassGreen);
                Raylib.DrawCubeWiresV(ground.Position, ground.Bounds.Size, borderBrown);
                Raylib.DrawGrid(20, 2f);

                foreach (var part in collisionManager.GetAllParts())
                {
                    part.Draw();
                }

                playerPart.Draw();

                Raylib.EndMode3D();

                int yOffset = 10;
                Raylib.DrawText("=== AXIOMFORGE ENGINE ===", 10, yOffset, 20, Color.White); yOffset += 25;
                Raylib.DrawText("=== VERSION 0.4.19 ===", 10, yOffset, 20, Color.White); yOffset += 25;
                Raylib.DrawText($"Position: ({player.Position.X:F1}, {player.Position.Y:F1}, {player.Position.Z:F1})", 10, yOffset, 20, Color.Black); yOffset += 25;
                Raylib.DrawText($"Parts: {collisionManager.GetAllParts().Count}", 10, yOffset, 20, Color.Black); yOffset += 25;
                Raylib.DrawText("WASD: Move | SPACE: Jump | Right-click: Orbit", 10, 690, 20, Color.Black);
                scriptManager.DrawUI();


                Raylib.EndDrawing();
            }

            Raylib.CloseWindow();
        }
    }
}