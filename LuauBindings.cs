using AxiomForge.UI;
using NLua;
using Raylib_cs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace AxiomForge.Scripting
{
    // ==================== SCRIPT MANAGER ====================
    public class ScriptManager : IDisposable
    {
        private Lua state;
        private Dictionary<string, LuaFunction> updateFunctions = new();
        private Dictionary<string, LuaFunction> startFunctions = new();
        private ScreenGui screenGui;

        public ScriptManager()
        {
            state = new Lua();
            RegisterGlobalBindings();
        }

        private void RegisterGlobalBindings()
        {
            // Register basic functions
            state["print"] = (Action<object>)((msg) => Console.WriteLine($"[LUA] {msg}"));

            // Create a proper Vector3 constructor that returns a CLR Vector3
            state["Vector3_new"] = (Func<float, float, float, Vector3>)((x, y, z) => new Vector3(x, y, z));

            // Helper to convert Lua table to Vector3
            state["ToVector3"] = (Func<object, Vector3>)((obj) =>
            {
                if (obj is Vector3 v) return v;
                if (obj is LuaTable table)
                {
                    float x = Convert.ToSingle(table["X"] ?? table["x"] ?? 0);
                    float y = Convert.ToSingle(table["Y"] ?? table["y"] ?? 0);
                    float z = Convert.ToSingle(table["Z"] ?? table["z"] ?? 0);
                    return new Vector3(x, y, z);
                }
                return Vector3.Zero;
            });

            state.DoString(@"
                function Vector3(x, y, z)
                    return Vector3_new(x or 0, y or 0, z or 0)
                end
            ");

            // Color constants
            state.DoString(@"
                Color = {
                    Red = { R = 255, G = 0, B = 0, A = 255 },
                    Green = { R = 0, G = 255, B = 0, A = 255 },
                    Blue = { R = 0, G = 0, B = 255, A = 255 },
                    Yellow = { R = 255, G = 255, B = 0, A = 255 },
                    Orange = { R = 255, G = 165, B = 0, A = 255 },
                    Black = { R = 0, G = 0, B = 0, A = 255 },
                    White = { R = 255, G = 255, B = 255, A = 255 }
                }
            ");

            // Math utilities
            state.DoString(@"
                math = math or {}
                function math.clamp(val, min, max)
                    return math.max(min, math.min(max, val))
                end
            ");
        }

        public void InitializeUI()
        {
            screenGui = new ScreenGui();

            // Create frame with anchor
            state["UI_CreateFrame"] = (Func<string, float, float, float, float, int, int, int, int, int, bool>)((name, x, y, w, h, r, g, b, a, anchorIdx) =>
            {
                try
                {
                    Anchor anchor = (Anchor)anchorIdx;
                    var frame = new Frame(name, new Vector2(x, y), new Vector2(w, h), new Color(r, g, b, a), anchor);
                    screenGui.AddElement(frame);
                    return true;
                }
                catch { return false; }
            });

            // Create text with anchor
            state["UI_CreateText"] = (Func<string, float, float, string, int, int, int, int, int, int, bool>)((name, x, y, text, fontSize, r, g, b, a, anchorIdx) =>
            {
                try
                {
                    Anchor anchor = (Anchor)anchorIdx;
                    var label = new TextLabel(name, new Vector2(x, y), text, fontSize, new Color(r, g, b, a), anchor);
                    screenGui.AddElement(label);
                    return true;
                }
                catch { return false; }
            });

            // Create health bar with anchor
            state["UI_CreateHealthBar"] = (Func<string, float, float, float, float, float, int, bool>)((name, x, y, w, h, maxHealth, anchorIdx) =>
            {
                try
                {
                    Anchor anchor = (Anchor)anchorIdx;
                    var healthBar = new HealthBar(name, new Vector2(x, y), new Vector2(w, h), maxHealth, anchor);
                    screenGui.AddElement(healthBar);
                    return true;
                }
                catch { return false; }
            });

            state["UI_UpdateHealthBar"] = (Action<string, float, float>)((name, current, max) =>
            {
                var healthBar = screenGui.GetElement<HealthBar>(name);
                if (healthBar != null)
                {
                    healthBar.CurrentHealth = current;
                    healthBar.MaxHealth = max;
                }
            });

            state["UI_UpdateText"] = (Action<string, string>)((name, text) =>
            {
                var label = screenGui.GetElement<TextLabel>(name);
                if (label != null)
                    label.Text = text;
            });

            state["UI_SetVisible"] = (Action<string, bool>)((name, visible) =>
            {
                var element = screenGui.GetElement<UIElement>(name);
                if (element != null)
                    element.Visible = visible;
            });

            // Create the UI table in Lua
            state.DoString(@"
    Anchor = {
        TopLeft = 0,
        TopCenter = 1,
        TopRight = 2,
        CenterLeft = 3,
        Center = 4,
        CenterRight = 5,
        BottomLeft = 6,
        BottomCenter = 7,
        BottomRight = 8
    }
    
    UI = {}
    
    function UI.CreateFrame(name, x, y, w, h, color, anchor)
        return UI_CreateFrame(name, x, y, w, h, color.R, color.G, color.B, color.A, anchor or 0)
    end
    
    function UI.CreateText(name, x, y, text, fontSize, color, anchor)
        return UI_CreateText(name, x, y, text, fontSize, color.R, color.G, color.B, color.A, anchor or 0)
    end
    
    function UI.CreateHealthBar(name, x, y, w, h, maxHealth, anchor)
        return UI_CreateHealthBar(name, x, y, w, h, maxHealth, anchor or 0)
    end
    
    function UI.UpdateHealthBar(name, current, max)
        UI_UpdateHealthBar(name, current, max)
    end
    
    function UI.UpdateText(name, text)
        UI_UpdateText(name, text)
    end
    
    function UI.SetVisible(name, visible)
        UI_SetVisible(name, visible)
    end
    
    print('UI system initialized with anchors!')
            ");

        }

        public void DrawUI()
        {
            screenGui?.Draw();
        }

        public void RegisterPlayer(Player player)
        {
            // Direct property access
            state["Player_GetIsAnchored"] = (Func<bool>)(() => player.IsAnchored);
            state["Player_SetIsAnchored"] = (Action<bool>)((v) => player.IsAnchored = v);
            state["Player_GetWalkSpeed"] = (Func<int>)(() => player.WalkSpeed);
            state["Player_SetWalkSpeed"] = (Action<int>)((v) => player.WalkSpeed = v);
            state["Player_GetJumpPower"] = (Func<int>)(() => player.JumpPower);
            state["Player_SetJumpPower"] = (Action<int>)((v) => player.JumpPower = v);
            state["Player_GetUserId"] = (Func<long>)(() => player.UserId);
            state["Player_GetUserName"] = (Func<string>)(() => player.UserName);
            state["Player_GetDisplayName"] = (Func<string>)(() => player.DisplayName);
            state["Player_SetDisplayName"] = (Action<string>)((v) => player.DisplayName = v);
            state["Player_GetHealth"] = (Func<int>)(() => player.Health);
            state["Player_SetHealth"] = (Action<int>)((v) => player.Health = v);
            state["Player_GetMaxHealth"] = (Func<int>)(() => player.MaxHealth);
            state["Player_SetMaxHealth"] = (Action<int>)((v) => player.MaxHealth = v);
            state["Player_GetPosition"] = (Func<Vector3>)(() => player.Position);
            state["Player_SetPosition"] = (Action<Vector3>)((v) => player.Position = v);
            state["Player_GetVelocity"] = (Func<Vector3>)(() => player.Velocity);

            state["Player_SetVelocity"] = (Action<object>)((v) =>
            {
                if (v is Vector3 vec)
                    player.Velocity = vec;
                else if (v is LuaTable table)
                {
                    float x = Convert.ToSingle(table["X"] ?? table["x"] ?? 0);
                    float y = Convert.ToSingle(table["Y"] ?? table["y"] ?? 0);
                    float z = Convert.ToSingle(table["Z"] ?? table["z"] ?? 0);
                    player.Velocity = new Vector3(x, y, z);
                }
                else if (v is double d)
                    player.Velocity = new Vector3((float)d, 0, 0);
            });

            state["Player_TakeDamage"] = (Action<int>)((amount) => player.TakeDamage(amount));
            state["Player_Heal"] = (Action<int>)((amount) => player.Heal(amount));
            state["Player_Respawn"] = (Action)(() => player.Respawn());
            state["Player_Jump"] = (Action)(() =>
            {
                player.Velocity = new Vector3(player.Velocity.X, player.JumpPower, player.Velocity.Z);
            });

            state.DoString(@"
                Player = {}
                function Player.IsAnchored() return Player_GetIsAnchored() end
                function Player.SetIsAnchored(v) Player_SetIsAnchored(v) end
                function Player.WalkSpeed() return Player_GetWalkSpeed() end
                function Player.SetWalkSpeed(v) Player_SetWalkSpeed(v) end
                function Player.JumpPower() return Player_GetJumpPower() end
                function Player.SetJumpPower(v) Player_SetJumpPower(v) end
                function Player.UserId() return Player_GetUserId() end
                function Player.UserName() return Player_GetUserName() end
                function Player.DisplayName() return Player_GetDisplayName() end
                function Player.SetDisplayName(v) Player_SetDisplayName(v) end
                function Player.Health() return Player_GetHealth() end
                function Player.SetHealth(v) Player_SetHealth(v) end
                function Player.MaxHealth() return Player_GetMaxHealth() end
                function Player.SetMaxHealth(v) Player_SetMaxHealth(v) end
                function Player.Position() return Player_GetPosition() end
                function Player.SetPosition(v) Player_SetPosition(v) end
                function Player.Velocity() return Player_GetVelocity() end
                function Player.SetVelocity(v) Player_SetVelocity(v) end
                function Player.TakeDamage(amount) Player_TakeDamage(amount) end
                function Player.Heal(amount) Player_Heal(amount) end
                function Player.Respawn() Player_Respawn() end
                function Player.Jump() Player_Jump() end
            ");
        }

        public void RegisterPart(Part part)
        {
            string partName = part.Name.Replace(" ", "_").Replace("-", "_");

            state[$"{partName}_GetName"] = (Func<string>)(() => part.Name);
            state[$"{partName}_SetName"] = (Action<string>)((v) => part.Name = v);
            state[$"{partName}_GetPosition"] = (Func<Vector3>)(() => part.Position);
            state[$"{partName}_SetPosition"] = (Action<Vector3>)((v) => part.Position = v);
            state[$"{partName}_GetColor"] = (Func<Color>)(() => part.Color);
            state[$"{partName}_SetColor"] = (Action<Color>)((v) => part.Color = v);
            state[$"{partName}_IsVisible"] = (Func<bool>)(() => part.IsVisible);
            state[$"{partName}_SetVisible"] = (Action<bool>)((v) => part.IsVisible = v);
            state[$"{partName}_GetRotation"] = (Func<Vector3>)(() => part.Rotation);
            state[$"{partName}_SetRotation"] = (Action<Vector3>)((v) => part.Rotation = v);

            state.DoString($@"
                {partName} = {{}}
                function {partName}.Name() return {partName}_GetName() end
                function {partName}.SetName(v) {partName}_SetName(v) end
                function {partName}.Position() return {partName}_GetPosition() end
                function {partName}.SetPosition(v) {partName}_SetPosition(v) end
                function {partName}.Color() return {partName}_GetColor() end
                function {partName}.SetColor(v) {partName}_SetColor(v) end
                function {partName}.IsVisible() return {partName}_IsVisible() end
                function {partName}.SetVisible(v) {partName}_SetVisible(v) end
                function {partName}.Rotation() return {partName}_GetRotation() end
                function {partName}.SetRotation(v) {partName}_SetRotation(v) end
            ");
        }

        public void RegisterPartScript(Part part, string scriptPath)
        {
            try
            {
                RegisterPart(part);
                state["self"] = part;
                state["part"] = part;

                string code = File.ReadAllText(scriptPath);
                state.DoString(code);

                var startFunc = state["OnStart"] as LuaFunction;
                var updateFunc = state["OnUpdate"] as LuaFunction;

                if (startFunc != null)
                    startFunctions[part.Name] = startFunc;
                if (updateFunc != null)
                    updateFunctions[part.Name] = updateFunc;

                startFunc?.Call();

                Console.WriteLine($"Loaded script for part: {part.Name}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Script error in {part.Name}: {ex.Message}");
            }
        }

        public void RegisterGlobalScript(string scriptPath, string name = "Global")
        {
            try
            {
                string code = File.ReadAllText(scriptPath);
                state.DoString(code);

                var startFunc = state["OnStart"] as LuaFunction;
                var updateFunc = state["OnUpdate"] as LuaFunction;

                if (startFunc != null)
                    startFunctions[name] = startFunc;
                if (updateFunc != null)
                    updateFunctions[name] = updateFunc;

                startFunc?.Call();

                Console.WriteLine($"Loaded global script: {scriptPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Script error in {scriptPath}: {ex.Message}");
            }
        }

        public void Update(float dt)
        {
            state["dt"] = dt;

            foreach (var (name, func) in updateFunctions)
            {
                try
                {
                    func.Call();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Update error in {name}: {ex.Message}");
                }
            }
        }

        public void Dispose()
        {
            state?.Dispose();
        }
    }
}