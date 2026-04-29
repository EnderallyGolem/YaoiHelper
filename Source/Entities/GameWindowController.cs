using System;
using System.Runtime.InteropServices;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;

namespace Celeste.Mod.YaoiHelper.Entities;

[Tracked(false)]
[CustomEntity("YaoiHelper/GameWindowController")]
public sealed class GameWindowController : Entity {

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_CreateWindow(string title, int x, int y, int w, int h, uint flags);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_CreateRenderer(IntPtr window, int index, uint flags);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_DestroyWindow(IntPtr window);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_RenderClear(IntPtr renderer);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_RenderPresent(IntPtr renderer);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetRenderDrawColor(IntPtr renderer, byte r, byte g, byte b, byte a);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_DestroyRenderer(IntPtr renderer);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_CreateTexture(IntPtr renderer, uint format, int access, int w, int h);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_UpdateTexture(IntPtr texture, IntPtr rect, IntPtr pixels, int pitch);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_RenderCopy(IntPtr renderer, IntPtr texture, IntPtr srcrect, IntPtr dstrect);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_DestroyTexture(IntPtr texture);

    private const uint PixelFormat = 0x16762004; // ABGR8888
    private const int TextureAccessStreaming = 1; // https://wiki.libsdl.org/SDL2/SDL_TextureAccess

    private IntPtr _newWindow;
    private IntPtr _newWindowRenderer;
    private IntPtr _sdlTexture;

    private Color[] _pixelBuffer;
    private GCHandle _pixelHandle;

    public static void ApplyHooks() {
        On.Celeste.Glitch.Apply += On_GlitchApply;
    }

    public static void RemoveHooks() {
        On.Celeste.Glitch.Apply -= On_GlitchApply;
    }

    public static void On_GlitchApply(On.Celeste.Glitch.orig_Apply orig, VirtualRenderTarget target, float timer, float seed, float amplitude) {
        orig(target, timer, seed, amplitude);
        Engine.Scene.Tracker.GetEntity<GameWindowController>()?.DrawToSecondary(GameplayBuffers.Level);
    }

    public GameWindowController(EntityData data, Vector2 offset) : base() {
    }

    public override void Awake(Scene scene) {
        _newWindow = SDL_CreateWindow("this can render any rendertarget, currently GameplayBuffers.Level", 100, 100, 320*2, 180*2, 4);
        _newWindowRenderer = SDL_CreateRenderer(_newWindow, -1, 2);

        // Create a texture on the NEW window that matches the game's resolution
        _sdlTexture = SDL_CreateTexture(_newWindowRenderer, PixelFormat, TextureAccessStreaming, 320, 180);

        _pixelBuffer = new Color[320 * 180];
        _pixelHandle = GCHandle.Alloc(_pixelBuffer, GCHandleType.Pinned);
    }

    public void DrawToSecondary(RenderTarget2D target) {
        if (_newWindowRenderer == IntPtr.Zero || target == null) return;

        // 1. GPU -> RAM
        target.GetData(_pixelBuffer);

        // RAM -> Secondary GPU, Pitch is Width * BytesPerPixel
        SDL_UpdateTexture(_sdlTexture, IntPtr.Zero, _pixelHandle.AddrOfPinnedObject(), 1280);

        // Render
        SDL_RenderClear(_newWindowRenderer); // Clear screen
        SDL_RenderCopy(_newWindowRenderer, _sdlTexture, IntPtr.Zero, IntPtr.Zero); // Add over texture
        SDL_RenderPresent(_newWindowRenderer); // Display
    }

    public override void Removed(Scene scene) {
        if (_pixelHandle.IsAllocated) _pixelHandle.Free();
        SDL_DestroyTexture(_sdlTexture);
        SDL_DestroyRenderer(_newWindowRenderer);
        SDL_DestroyWindow(_newWindow);
        base.Removed(scene);
    }
}
