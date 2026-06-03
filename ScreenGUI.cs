using Raylib_cs;
using System.Numerics;
using System.Collections.Generic;
using System;

namespace AxiomForge.UI
{
    // UI Element Types
    public enum UIElementType
    {
        Frame,
        TextLabel,
        Button,
        HealthBar,
        Image
    }

    // Anchor positions for automatic positioning
    public enum Anchor
    {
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

    // Base UI Element
    public abstract class UIElement
    {
        public string Name { get; set; }
        public UIElementType Type { get; protected set; }
        public Vector2 Position { get; set; }
        public Vector2 Size { get; set; }
        public Color Color { get; set; }
        public bool Visible { get; set; } = true;
        public Anchor Anchor { get; set; } = Anchor.TopLeft;
        public int ZIndex { get; set; } = 0;
        public object Tag { get; set; }

        protected UIElement(string name, Vector2 position, Vector2 size, Color color)
        {
            Name = name;
            Position = position;
            Size = size;
            Color = color;
        }

        protected Vector2 GetAnchoredPosition(int screenWidth, int screenHeight)
        {
            float x = 0;
            float y = 0;

            switch (Anchor)
            {
                case Anchor.TopLeft:
                    x = Position.X;
                    y = Position.Y;
                    break;
                case Anchor.TopCenter:
                    x = (screenWidth / 2) - (Size.X / 2) + Position.X;
                    y = Position.Y;
                    break;
                case Anchor.TopRight:
                    x = screenWidth - Size.X - Position.X;
                    y = Position.Y;
                    break;
                case Anchor.CenterLeft:
                    x = Position.X;
                    y = (screenHeight / 2) - (Size.Y / 2) + Position.Y;
                    break;
                case Anchor.Center:
                    x = (screenWidth / 2) - (Size.X / 2) + Position.X;
                    y = (screenHeight / 2) - (Size.Y / 2) + Position.Y;
                    break;
                case Anchor.CenterRight:
                    x = screenWidth - Size.X - Position.X;
                    y = (screenHeight / 2) - (Size.Y / 2) + Position.Y;
                    break;
                case Anchor.BottomLeft:
                    x = Position.X;
                    y = screenHeight - Size.Y - Position.Y;
                    break;
                case Anchor.BottomCenter:
                    x = (screenWidth / 2) - (Size.X / 2) + Position.X;
                    y = screenHeight - Size.Y - Position.Y;
                    break;
                case Anchor.BottomRight:
                    x = screenWidth - Size.X - Position.X;
                    y = screenHeight - Size.Y - Position.Y;
                    break;
            }

            return new Vector2(x, y);
        }

        public abstract void Draw(int screenWidth, int screenHeight);
    }

    // Frame (simple rectangle)
    public class Frame : UIElement
    {
        public bool Border { get; set; } = true;
        public Color BorderColor { get; set; } = Color.Black;

        public Frame(string name, Vector2 position, Vector2 size, Color color, Anchor anchor = Anchor.TopLeft)
            : base(name, position, size, color)
        {
            Type = UIElementType.Frame;
            Anchor = anchor;
        }

        public override void Draw(int screenWidth, int screenHeight)
        {
            if (!Visible) return;
            Vector2 pos = GetAnchoredPosition(screenWidth, screenHeight);
            Raylib.DrawRectangle((int)pos.X, (int)pos.Y, (int)Size.X, (int)Size.Y, Color);
            if (Border)
                Raylib.DrawRectangleLines((int)pos.X, (int)pos.Y, (int)Size.X, (int)Size.Y, BorderColor);
        }
    }

    // Text Label
    public class TextLabel : UIElement
    {
        public string Text { get; set; }
        public int FontSize { get; set; } = 20;
        public Color TextColor { get; set; } = Color.Black;

        public TextLabel(string name, Vector2 position, string text, int fontSize, Color textColor, Anchor anchor = Anchor.TopLeft)
            : base(name, position, Vector2.Zero, Color.White)
        {
            Type = UIElementType.TextLabel;
            Text = text;
            FontSize = fontSize;
            TextColor = textColor;
            Anchor = anchor;
        }

        public override void Draw(int screenWidth, int screenHeight)
        {
            if (!Visible) return;
            // First measure text to get size
            Size = Raylib.MeasureTextEx(Raylib.GetFontDefault(), Text, FontSize, 1);
            Vector2 pos = GetAnchoredPosition(screenWidth, screenHeight);
            Raylib.DrawText(Text, (int)pos.X, (int)pos.Y, FontSize, TextColor);
        }
    }

    // Button
    public class Button : UIElement
    {
        public string Text { get; set; }
        public int FontSize { get; set; } = 20;
        public Color TextColor { get; set; } = Color.White;
        public Color HoverColor { get; set; }
        public Color ClickColor { get; set; }
        public Action OnClick { get; set; }

        public Button(string name, Vector2 position, Vector2 size, string text, Color color, Action onClick = null, Anchor anchor = Anchor.TopLeft)
            : base(name, position, size, color)
        {
            Type = UIElementType.Button;
            Text = text;
            OnClick = onClick;
            Anchor = anchor;
            HoverColor = new Color(
                Math.Min(Color.R + 30, 255),
                Math.Min(Color.G + 30, 255),
                Math.Min(Color.B + 30, 255),
                Color.A
            );
            ClickColor = new Color(
                Math.Max(Color.R - 30, 0),
                Math.Max(Color.G - 30, 0),
                Math.Max(Color.B - 30, 0),
                Color.A
            );
        }

        public override void Draw(int screenWidth, int screenHeight)
        {
            if (!Visible) return;
            Vector2 pos = GetAnchoredPosition(screenWidth, screenHeight);

            Raylib.DrawRectangle((int)pos.X, (int)pos.Y, (int)Size.X, (int)Size.Y, Color);
            Raylib.DrawRectangleLines((int)pos.X, (int)pos.Y, (int)Size.X, (int)Size.Y, Color.Black);

            Vector2 textSize = Raylib.MeasureTextEx(Raylib.GetFontDefault(), Text, FontSize, 1);
            float textX = pos.X + (Size.X / 2) - (textSize.X / 2);
            float textY = pos.Y + (Size.Y / 2) - (textSize.Y / 2);
            Raylib.DrawText(Text, (int)textX, (int)textY, FontSize, TextColor);
        }
    }

    // Health Bar
    public class HealthBar : UIElement
    {
        public float CurrentHealth { get; set; }
        public float MaxHealth { get; set; }
        public Color BarColor { get; set; } = Color.Green;
        public Color BackgroundColor { get; set; } = Color.Gray;
        public bool ShowText { get; set; } = true;

        public HealthBar(string name, Vector2 position, Vector2 size, float maxHealth, Anchor anchor = Anchor.TopLeft)
            : base(name, position, size, Color.White)
        {
            Type = UIElementType.HealthBar;
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
            Anchor = anchor;
        }

        public override void Draw(int screenWidth, int screenHeight)
        {
            if (!Visible) return;
            Vector2 pos = GetAnchoredPosition(screenWidth, screenHeight);

            // Draw background
            Raylib.DrawRectangle((int)pos.X, (int)pos.Y, (int)Size.X, (int)Size.Y, BackgroundColor);
            Raylib.DrawRectangleLines((int)pos.X, (int)pos.Y, (int)Size.X, (int)Size.Y, Color.Black);

            // Draw health fill
            float healthPercent = CurrentHealth / MaxHealth;
            float fillWidth = Size.X * Math.Clamp(healthPercent, 0, 1);
            Raylib.DrawRectangle((int)pos.X, (int)pos.Y, (int)fillWidth, (int)Size.Y, BarColor);

            // Draw text
            if (ShowText)
            {
                string text = $"{CurrentHealth:F0}/{MaxHealth:F0}";
                int fontSize = (int)(Size.Y * 0.6f);
                Vector2 textSize = Raylib.MeasureTextEx(Raylib.GetFontDefault(), text, fontSize, 1);
                float textX = pos.X + (Size.X / 2) - (textSize.X / 2);
                float textY = pos.Y + (Size.Y / 2) - (textSize.Y / 2);
                Raylib.DrawText(text, (int)textX, (int)textY, fontSize, Color.Black);
            }
        }
    }

    // Screen GUI Manager
    public class ScreenGui
    {
        private List<UIElement> elements = new List<UIElement>();
        private Dictionary<string, UIElement> elementMap = new Dictionary<string, UIElement>();
        private int screenWidth, screenHeight;

        public ScreenGui()
        {
            screenWidth = Raylib.GetScreenWidth();
            screenHeight = Raylib.GetScreenHeight();
        }

        public void UpdateSize()
        {
            screenWidth = Raylib.GetScreenWidth();
            screenHeight = Raylib.GetScreenHeight();
        }

        public T AddElement<T>(T element) where T : UIElement
        {
            elements.Add(element);
            elementMap[element.Name] = element;
            elements.Sort((a, b) => a.ZIndex.CompareTo(b.ZIndex));
            return element;
        }

        public T GetElement<T>(string name) where T : UIElement
        {
            if (elementMap.TryGetValue(name, out var element))
                return element as T;
            return null;
        }

        public void RemoveElement(string name)
        {
            var element = GetElement<UIElement>(name);
            if (element != null)
            {
                elements.Remove(element);
                elementMap.Remove(name);
            }
        }

        public void Clear()
        {
            elements.Clear();
            elementMap.Clear();
        }

        public void Draw()
        {
            UpdateSize();
            foreach (var element in elements)
            {
                element.Draw(screenWidth, screenHeight);
            }
        }
    }
}