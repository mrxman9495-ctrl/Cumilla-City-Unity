package com.xeno.cumillacitytest;

// CUMILLA CITY v0.2 - Android-native OpenGL ES 2.0.
// Scene layout from the owner's Unity CumillaCity.cs (Claude script), upgraded
// toward realistic: procedural textures (asphalt/concrete/facades with Bangla
// signboards/brick/foliage), sky gradient + sun + clouds, fog, blob shadows,
// balconies/AC/wires, detailed CNG/car, animated human-proportion player.
// Honest: stylised-realistic prototype, NOT GTA/photorealistic. Unity licence
// is blocked here, so this is a native port, clearly not Unity.

import android.app.Activity;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.RectF;
import android.graphics.Shader;
import android.opengl.GLES20;
import android.opengl.GLSurfaceView;
import android.opengl.GLUtils;
import android.opengl.Matrix;
import android.os.Bundle;
import android.view.MotionEvent;
import android.view.View;
import android.widget.FrameLayout;
import android.widget.TextView;

import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.FloatBuffer;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Random;

import javax.microedition.khronos.egl.EGLConfig;
import javax.microedition.khronos.opengles.GL10;

public class MainActivity extends Activity {
    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        FrameLayout root = new FrameLayout(this);
        GameView view = new GameView(this);
        root.addView(view);
        TextView hud = new TextView(this);
        hud.setText("YASIN  Lv.1\n$ 2,500\nGo to Circuit House");
        hud.setTextColor(Color.WHITE);
        hud.setTextSize(18);
        hud.setPadding(24, 16, 24, 16);
        hud.setBackgroundColor(0x66000000);
        FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(
                FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT);
        lp.setMargins(20, 20, 0, 0);
        root.addView(hud, lp);
        TextView hint = new TextView(this);
        hint.setText("Left side drag = move / turn   •   v0.2");
        hint.setTextColor(0xCCFFFFFF);
        hint.setTextSize(13);
        FrameLayout.LayoutParams lp2 = new FrameLayout.LayoutParams(
                FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT);
        lp2.gravity = android.view.Gravity.BOTTOM | android.view.Gravity.CENTER_HORIZONTAL;
        lp2.setMargins(0, 0, 0, 14);
        root.addView(hint, lp2);
        setContentView(root);
    }

    static class Input { static volatile float moveX, moveY; }

    static class GameView extends GLSurfaceView {
        float stickStartX, stickStartY;
        boolean touching;
        GameView(android.content.Context c) {
            super(c);
            setEGLContextClientVersion(2);
            setRenderer(new GameRenderer());
            setRenderMode(RENDERMODE_CONTINUOUSLY);
        }
        @Override public boolean onTouchEvent(MotionEvent e) {
            switch (e.getActionMasked()) {
                case MotionEvent.ACTION_DOWN:
                    stickStartX = e.getX(); stickStartY = e.getY(); touching = true; break;
                case MotionEvent.ACTION_MOVE:
                    if (touching && stickStartX < getWidth() / 2f) {
                        float dx = (e.getX() - stickStartX) / 100f;
                        float dy = -(e.getY() - stickStartY) / 100f;
                        float len = (float) Math.sqrt(dx * dx + dy * dy);
                        if (len > 1) { dx /= len; dy /= len; }
                        Input.moveX = dx; Input.moveY = dy;
                    }
                    break;
                default:
                    touching = false; Input.moveX = 0; Input.moveY = 0; break;
            }
            return true;
        }
    }

    // texture ids
    static final int T_WHITE = 0, T_ASPHALT = 1, T_CONCRETE = 2, T_DIRT = 3,
            T_FACADE0 = 4, T_FACADE1 = 5, T_FACADE2 = 6, T_FACADE3 = 7,
            T_BRICK = 8, T_ROOF = 9, T_FOLIAGE = 10, T_TRUNK = 11,
            T_STONE = 12, T_GATE = 13, T_CLOUD = 14, T_WOOD = 15,
            T_SHIRT = 16, T_COUNT = 17;

    static float[] col(float r, float g, float b) { return new float[]{r, g, b}; }
    static final float[] WHITE = col(1, 1, 1);

    /** Vertex batcher: pos3 uv2 rgb3 alpha1 = 9 floats, grouped by texture. */
    static class Geom {
        final Map<Integer, List<Float>> batches = new HashMap<>();
        List<Float> list(int tex) {
            List<Float> l = batches.get(tex);
            if (l == null) { l = new ArrayList<>(); batches.put(tex, l); }
            return l;
        }
        void vert(List<Float> l, float[] p, float u, float v, float[] c, float shade, float a) {
            l.add(p[0]); l.add(p[1]); l.add(p[2]); l.add(u); l.add(v);
            l.add(c[0] * shade); l.add(c[1] * shade); l.add(c[2] * shade); l.add(a);
        }
        void quad(int tex, float[] a, float[] b, float[] c, float[] d,
                  float u0, float v0, float u1, float v1, float[] colr, float shade, float alpha) {
            List<Float> l = list(tex);
            float[][] pts = {a, b, c, a, c, d};
            float[][] uv = {{u0, v0}, {u1, v0}, {u1, v1}, {u0, v0}, {u1, v1}, {u0, v1}};
            for (int i = 0; i < 6; i++) vert(l, pts[i], uv[i][0], uv[i][1], colr, shade, alpha);
        }
        // horizontal quad (ground), uv repeats by size
        void ground(int tex, float x, float y, float z, float w, float d, float rep, float[] c, float alpha) {
            quad(tex, new float[]{x - w/2, y, z + d/2}, new float[]{x + w/2, y, z + d/2},
                    new float[]{x + w/2, y, z - d/2}, new float[]{x - w/2, y, z - d/2},
                    0, 0, w / rep, d / rep, c, 1f, alpha);
        }
        void box(int texSide, int texTop, float x, float y, float z, float w, float h, float d,
                 float[] c, float uRep, float vRep) {
            float x0 = x - w/2, x1 = x + w/2, y0 = y - h/2, y1 = y + h/2, z0 = z - d/2, z1 = z + d/2;
            quad(texTop, new float[]{x0,y1,z1}, new float[]{x1,y1,z1}, new float[]{x1,y1,z0}, new float[]{x0,y1,z0},
                    0, 0, Math.max(1, w/4), Math.max(1, d/4), c, 1.0f, 1);
            quad(texSide, new float[]{x0,y0,z1}, new float[]{x1,y0,z1}, new float[]{x1,y1,z1}, new float[]{x0,y1,z1},
                    0, vRep, uRep, 0, c, 0.88f, 1); // +z
            quad(texSide, new float[]{x1,y0,z0}, new float[]{x0,y0,z0}, new float[]{x0,y1,z0}, new float[]{x1,y1,z0},
                    0, vRep, uRep, 0, c, 0.68f, 1); // -z
            quad(texSide, new float[]{x1,y0,z1}, new float[]{x1,y0,z0}, new float[]{x1,y1,z0}, new float[]{x1,y1,z1},
                    0, vRep, uRep, 0, c, 0.78f, 1); // +x
            quad(texSide, new float[]{x0,y0,z0}, new float[]{x0,y0,z1}, new float[]{x0,y1,z1}, new float[]{x0,y1,z0},
                    0, vRep, uRep, 0, c, 0.6f, 1); // -x
        }
        void boxC(float x, float y, float z, float w, float h, float d, float[] c) {
            box(T_WHITE, T_WHITE, x, y, z, w, h, d, c, 1, 1);
        }
        void sphere(int tex, float cx, float cy, float cz, float sx, float sy, float sz, float[] c, float shade) {
            int lat = 7, lon = 10;
            for (int i = 0; i < lat; i++) {
                double t0 = Math.PI * i / lat, t1 = Math.PI * (i + 1) / lat;
                for (int j = 0; j < lon; j++) {
                    double p0 = 2 * Math.PI * j / lon, p1 = 2 * Math.PI * (j + 1) / lon;
                    float[][] pts = new float[4][3];
                    double[][] tp = {{t0,p0},{t0,p1},{t1,p1},{t1,p0}};
                    for (int k = 0; k < 4; k++) {
                        pts[k][0] = cx + (float)(sx/2 * Math.sin(tp[k][0]) * Math.cos(tp[k][1]));
                        pts[k][1] = cy + (float)(sy/2 * Math.cos(tp[k][0]));
                        pts[k][2] = cz + (float)(sz/2 * Math.sin(tp[k][0]) * Math.sin(tp[k][1]));
                    }
                    float s = shade * (0.75f + 0.25f * (float) Math.sin(tp[0][0]));
                    quad(tex, pts[0], pts[1], pts[2], pts[3],
                            (float) j / lon * 2, (float) i / lat * 2,
                            (float) (j + 1) / lon * 2, (float) (i + 1) / lat * 2, c, s, 1);
                }
            }
        }
        // cylinder axis Y (pole/trunk) or X (wheel)
        void cyl(int tex, float cx, float cy, float cz, float r, float h, float[] c, boolean axisX) {
            int n = 12;
            for (int i = 0; i < n; i++) {
                double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n;
                float s0 = (float) Math.sin(a0), c0 = (float) Math.cos(a0);
                float s1 = (float) Math.sin(a1), c1 = (float) Math.cos(a1);
                float shade = 0.65f + 0.35f * Math.abs(c0);
                if (axisX) {
                    quad(tex, new float[]{cx - h/2, cy + r*c0, cz + r*s0},
                            new float[]{cx - h/2, cy + r*c1, cz + r*s1},
                            new float[]{cx + h/2, cy + r*c1, cz + r*s1},
                            new float[]{cx + h/2, cy + r*c0, cz + r*s0},
                            0, 0, 1, 1, c, shade, 1);
                    // hub caps
                    quad(tex, new float[]{cx - h/2 - .01f, cy - r, cz - r}, new float[]{cx - h/2 - .01f, cy - r, cz + r},
                            new float[]{cx - h/2 - .01f, cy + r, cz + r}, new float[]{cx - h/2 - .01f, cy + r, cz - r},
                            0, 0, 1, 1, c, 0.9f, 1);
                    quad(tex, new float[]{cx + h/2 + .01f, cy - r, cz + r}, new float[]{cx + h/2 + .01f, cy - r, cz - r},
                            new float[]{cx + h/2 + .01f, cy + r, cz - r}, new float[]{cx + h/2 + .01f, cy + r, cz + r},
                            0, 0, 1, 1, c, 0.9f, 1);
                } else {
                    quad(tex, new float[]{cx + r*c0, cy - h/2, cz + r*s0},
                            new float[]{cx + r*c1, cy - h/2, cz + r*s1},
                            new float[]{cx + r*c1, cy + h/2, cz + r*s1},
                            new float[]{cx + r*c0, cy + h/2, cz + r*s0},
                            (float) i / n * 2, 1, (float) (i + 1) / n * 2, 0, c, shade, 1);
                }
            }
        }
        void cone(int tex, float cx, float cy, float cz, float r, float h, float[] c) {
            int n = 14;
            for (int i = 0; i < n; i++) {
                double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n;
                quad(tex, new float[]{cx + (float)(r*Math.cos(a0)), cy, cz + (float)(r*Math.sin(a0))},
                        new float[]{cx + (float)(r*Math.cos(a1)), cy, cz + (float)(r*Math.sin(a1))},
                        new float[]{cx, cy + h, cz}, new float[]{cx, cy + h, cz},
                        0, 1, 1, 0, c, (i % 2 == 0) ? 0.95f : 0.75f, 1);
            }
        }
        // thin beam between two points (wires, rails)
        void beam(float[] a, float[] b, float t, float[] c) {
            float mx = (a[0] + b[0]) / 2, my = (a[1] + b[1]) / 2, mz = (a[2] + b[2]) / 2;
            float dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2];
            float len = (float) Math.sqrt(dx*dx + dy*dy + dz*dz);
            // axis-aligned approximation: choose dominant axis
            if (Math.abs(dz) >= Math.abs(dx) && Math.abs(dz) >= Math.abs(dy))
                boxC(mx, my, mz, t, t, len, c);
            else if (Math.abs(dx) >= Math.abs(dy))
                boxC(mx, my, mz, len, t, t, c);
            else
                boxC(mx, my, mz, t, len, t, c);
        }
        void shadow(float x, float z, float w, float d, float alpha) {
            ground(T_WHITE, x + 1.2f, 0.09f, z - 0.6f, w, d, 1, col(0.02f, 0.03f, 0.05f), alpha);
        }
    }

    static class Box {
        float x, z, w, d;
        Box(float x, float z, float w, float d) { this.x = x; this.z = z; this.w = w; this.d = d; }
    }

    // ---------- procedural textures ----------
    static Paint paint(int color) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setColor(color);
        return p;
    }
    static void noise(Canvas cv, int w, int h, int n, int[] colors, float maxR, Random rnd) {
        for (int i = 0; i < n; i++) {
            Paint p = paint(colors[rnd.nextInt(colors.length)]);
            p.setAlpha(40 + rnd.nextInt(90));
            float x = rnd.nextFloat() * w, y = rnd.nextFloat() * h, r = 1 + rnd.nextFloat() * maxR;
            cv.drawCircle(x, y, r, p);
        }
    }
    static Bitmap texAsphalt() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(11);
        cv.drawColor(Color.rgb(52, 54, 58));
        noise(cv, 256, 256, 2600, new int[]{Color.rgb(70,72,78), Color.rgb(38,40,44),
                Color.rgb(90,92,96), Color.rgb(60,58,54)}, 2.2f, rnd);
        Paint crack = paint(Color.rgb(30, 31, 34)); crack.setStrokeWidth(2);
        for (int i = 0; i < 7; i++) {
            float x = rnd.nextFloat() * 256, y = rnd.nextFloat() * 256;
            for (int s = 0; s < 5; s++) {
                float nx = x + (rnd.nextFloat() - .5f) * 60, ny = y + rnd.nextFloat() * 40;
                cv.drawLine(x, y, nx, ny, crack); x = nx; y = ny;
            }
        }
        // patch stains
        for (int i = 0; i < 6; i++) {
            Paint p = paint(Color.rgb(40, 41, 45)); p.setAlpha(70);
            cv.drawOval(new RectF(rnd.nextFloat()*200, rnd.nextFloat()*200,
                    60 + rnd.nextFloat()*120, 40 + rnd.nextFloat()*80), p);
        }
        return b;
    }
    static Bitmap texConcrete() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(22);
        cv.drawColor(Color.rgb(168, 160, 148));
        noise(cv, 256, 256, 1800, new int[]{Color.rgb(150,142,130), Color.rgb(186,178,164),
                Color.rgb(132,124,112)}, 2.5f, rnd);
        Paint line = paint(Color.rgb(110, 102, 92)); line.setStrokeWidth(4);
        cv.drawLine(0, 2, 256, 2, line); cv.drawLine(2, 0, 2, 256, line);
        cv.drawLine(0, 128, 256, 128, line); cv.drawLine(128, 0, 128, 256, line);
        return b;
    }
    static Bitmap texDirt() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(33);
        cv.drawColor(Color.rgb(122, 108, 82));
        noise(cv, 256, 256, 2200, new int[]{Color.rgb(100,88,64), Color.rgb(142,126,96),
                Color.rgb(86,110,60), Color.rgb(70,96,52)}, 4f, rnd);
        return b;
    }
    static Bitmap texBrick() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(44);
        cv.drawColor(Color.rgb(176, 168, 156));
        int bh = 20, bw = 62;
        for (int row = 0; row * bh < 256; row++) {
            int off = (row % 2) * bw / 2;
            for (int x = -1; x < 5; x++) {
                int r = 148 + rnd.nextInt(40), g = 74 + rnd.nextInt(26), bl = 52 + rnd.nextInt(20);
                cv.drawRect(x * bw + off + 2, row * bh + 2, x * bw + off + bw - 2, row * bh + bh - 2,
                        paint(Color.rgb(r, g, bl)));
            }
        }
        noise(cv, 256, 256, 500, new int[]{Color.rgb(90,60,44), Color.rgb(200,180,160)}, 2f, rnd);
        return b;
    }
    static Bitmap texRoof() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(55);
        cv.drawColor(Color.rgb(128, 124, 118));
        noise(cv, 256, 256, 1500, new int[]{Color.rgb(110,106,100), Color.rgb(148,144,136),
                Color.rgb(96,100,92)}, 3f, rnd);
        Paint p = paint(Color.rgb(90, 92, 88)); p.setStrokeWidth(3);
        cv.drawLine(0, 128, 256, 128, p); cv.drawLine(128, 0, 128, 256, p);
        return b;
    }
    static Bitmap texFoliage() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(66);
        cv.drawColor(Color.rgb(34, 84, 36));
        int[] greens = {Color.rgb(24,66,28), Color.rgb(44,110,44), Color.rgb(62,138,54),
                Color.rgb(86,160,66), Color.rgb(30,92,52), Color.rgb(120,178,80)};
        for (int i = 0; i < 900; i++) {
            Paint p = paint(greens[rnd.nextInt(greens.length)]);
            p.setAlpha(150 + rnd.nextInt(105));
            float x = rnd.nextFloat() * 256, y = rnd.nextFloat() * 256;
            cv.drawOval(new RectF(x, y, x + 8 + rnd.nextFloat() * 16, y + 5 + rnd.nextFloat() * 9), p);
        }
        return b;
    }
    static Bitmap texTrunk() {
        Bitmap b = Bitmap.createBitmap(128, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(77);
        cv.drawColor(Color.rgb(92, 64, 40));
        for (int i = 0; i < 46; i++) {
            Paint p = paint(rnd.nextBoolean() ? Color.rgb(70,48,30) : Color.rgb(118,86,54));
            p.setStrokeWidth(2 + rnd.nextFloat() * 4);
            float x = rnd.nextFloat() * 128;
            cv.drawLine(x, 0, x + (rnd.nextFloat() - .5f) * 24, 256, p);
        }
        return b;
    }
    static Bitmap texStone() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(88);
        cv.drawColor(Color.rgb(186, 182, 170));
        noise(cv, 256, 256, 1200, new int[]{Color.rgb(168,164,152), Color.rgb(202,198,186),
                Color.rgb(150,148,138)}, 3f, rnd);
        Paint line = paint(Color.rgb(140, 136, 126)); line.setStrokeWidth(3);
        for (int y = 0; y <= 256; y += 64) cv.drawLine(0, y, 256, y, line);
        for (int x = 0; x <= 256; x += 85) cv.drawLine(x, 0, x, 256, line);
        return b;
    }
    static Bitmap texWood() {
        Bitmap b = Bitmap.createBitmap(256, 256, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(99);
        cv.drawColor(Color.rgb(138, 98, 58));
        for (int x = 0; x < 256; x += 42) {
            cv.drawRect(x, 0, x + 3, 256, paint(Color.rgb(96, 66, 38)));
            for (int i = 0; i < 9; i++) {
                Paint p = paint(Color.rgb(160, 118, 72)); p.setStrokeWidth(2);
                float gx = x + 4 + rnd.nextFloat() * 36;
                cv.drawLine(gx, 0, gx + (rnd.nextFloat() - .5f) * 8, 256, p);
            }
        }
        return b;
    }
    static Bitmap texShirt() {
        Bitmap b = Bitmap.createBitmap(128, 128, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b);
        cv.drawColor(Color.rgb(18, 110, 118));
        for (int y = 0; y < 128; y += 16) cv.drawRect(0, y, 128, y + 5, paint(Color.rgb(14, 88, 96)));
        cv.drawRect(0, 0, 128, 14, paint(Color.rgb(240, 180, 40)));
        return b;
    }
    static Bitmap texCloud() {
        Bitmap b = Bitmap.createBitmap(256, 128, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(111);
        for (int i = 0; i < 42; i++) {
            Paint p = paint(Color.WHITE);
            p.setAlpha(28 + rnd.nextInt(60));
            float x = 30 + rnd.nextFloat() * 196, y = 44 + rnd.nextFloat() * 40;
            float r = 16 + rnd.nextFloat() * 34;
            cv.drawOval(new RectF(x - r, y - r * .45f, x + r, y + r * .45f), p);
        }
        return b;
    }
    static Bitmap texGate() {
        Bitmap b = Bitmap.createBitmap(1024, 192, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b);
        Paint bg = new Paint();
        bg.setShader(new LinearGradient(0, 0, 0, 192, Color.rgb(16, 92, 52), Color.rgb(10, 60, 36), Shader.TileMode.CLAMP));
        cv.drawRect(0, 0, 1024, 192, bg);
        cv.drawRect(0, 0, 1024, 10, paint(Color.rgb(240, 200, 60)));
        cv.drawRect(0, 182, 1024, 192, paint(Color.rgb(240, 200, 60)));
        Paint t = paint(Color.WHITE);
        t.setTextAlign(Paint.Align.CENTER); t.setFakeBoldText(true); t.setTextSize(104);
        t.setShadowLayer(6, 3, 3, Color.BLACK);
        cv.drawText("কুমিল্লা  CUMILLA", 512, 128, t);
        return b;
    }
    /** Building facade: shopfront + signboard at bottom, window floors above. */
    static Bitmap texFacade(int wall, int trim, String shopBn, String shopEn, int signBg, long seed) {
        int W = 512, H = 1024;
        Bitmap b = Bitmap.createBitmap(W, H, Bitmap.Config.ARGB_8888);
        Canvas cv = new Canvas(b); Random rnd = new Random(seed);
        cv.drawColor(wall);
        noise(cv, W, H, 1600, new int[]{Color.argb(255, 0, 0, 0), Color.WHITE}, 2f, rnd);
        // weather stains
        for (int i = 0; i < 14; i++) {
            Paint p = paint(Color.rgb(70, 66, 58)); p.setAlpha(26 + rnd.nextInt(30));
            float x = rnd.nextFloat() * W;
            cv.drawRect(x, rnd.nextFloat() * 300, x + 8 + rnd.nextFloat() * 30, 500 + rnd.nextFloat() * 420, p);
        }
        int floors = 5, shopH = 210, floorH = (H - shopH) / floors;
        for (int f = 0; f < floors; f++) {
            int top = f * floorH;
            cv.drawRect(0, top + floorH - 8, W, top + floorH, paint(trim)); // slab line
            for (int k = 0; k < 4; k++) {
                int wx = 34 + k * 122, wy = top + 26, ww = 82, wh = floorH - 56;
                cv.drawRect(wx - 6, wy - 6, wx + ww + 6, wy + wh + 6, paint(Color.rgb(238, 236, 230)));
                Paint glass = new Paint();
                int gTop = rnd.nextInt(4) == 0 ? Color.rgb(255, 214, 140) : Color.rgb(150, 196, 224);
                int gBot = rnd.nextInt(4) == 0 ? Color.rgb(214, 150, 80) : Color.rgb(52, 84, 110);
                glass.setShader(new LinearGradient(wx, wy, wx + ww, wy + wh, gTop, gBot, Shader.TileMode.CLAMP));
                cv.drawRect(wx, wy, wx + ww, wy + wh, glass);
                if (rnd.nextBoolean()) { // curtain
                    Paint cur = paint(Color.rgb(226, 220, 204)); cur.setAlpha(200);
                    cv.drawRect(wx, wy, wx + ww / 3, wy + wh, cur);
                }
                Paint bar = paint(Color.rgb(60, 62, 66)); bar.setStrokeWidth(4);
                cv.drawLine(wx + ww / 2, wy, wx + ww / 2, wy + wh, bar);
                cv.drawLine(wx, wy + wh / 2, wx + ww, wy + wh / 2, bar);
                if (rnd.nextInt(3) == 0) { // AC unit under window
                    int ax = wx + 12, ay = wy + wh + 12;
                    cv.drawRect(ax, ay, ax + 58, ay + 40, paint(Color.rgb(214, 216, 218)));
                    Paint fan = paint(Color.rgb(120, 124, 128)); fan.setStrokeWidth(3);
                    cv.drawCircle(ax + 29, ay + 20, 14, fan);
                    cv.drawLine(ax + 4, ay + 8, ax + 54, ay + 8, fan);
                }
            }
        }
        // signboard
        int sy = H - shopH;
        cv.drawRect(0, sy, W, sy + 86, paint(signBg));
        cv.drawRect(0, sy + 82, W, sy + 86, paint(Color.rgb(240, 200, 60)));
        Paint st = paint(Color.WHITE);
        st.setTextAlign(Paint.Align.CENTER); st.setFakeBoldText(true); st.setTextSize(52);
        st.setShadowLayer(4, 2, 2, Color.BLACK);
        cv.drawText(shopBn, W / 2, sy + 60, st);
        Paint se = paint(Color.rgb(255, 232, 160));
        se.setTextAlign(Paint.Align.CENTER); se.setTextSize(24);
        // shopfront glass + door
        int gy = sy + 86;
        Paint shopGlass = new Paint();
        shopGlass.setShader(new LinearGradient(0, gy, 0, H, Color.rgb(120, 168, 196), Color.rgb(40, 62, 80), Shader.TileMode.CLAMP));
        cv.drawRect(16, gy + 10, W - 16, H - 8, shopGlass);
        cv.drawText(shopEn, W / 2, gy + 40, se);
        Paint frame = paint(Color.rgb(44, 46, 50)); frame.setStrokeWidth(6);
        for (int x = 16; x <= W - 16; x += 82) cv.drawLine(x, gy + 10, x, H - 8, frame);
        cv.drawRect(W / 2 - 34, gy + 34, W / 2 + 34, H - 8, paint(Color.rgb(30, 44, 58)));
        // goods hints inside
        for (int i = 0; i < 26; i++) {
            Paint p = paint(Color.HSVToColor(new float[]{rnd.nextFloat() * 360, .65f, .85f}));
            p.setAlpha(170);
            float x = 26 + rnd.nextFloat() * (W - 70), y = gy + 60 + rnd.nextFloat() * 46;
            cv.drawRect(x, y, x + 14 + rnd.nextFloat() * 20, y + 16 + rnd.nextFloat() * 22, p);
        }
        return b;
    }

    static class GameRenderer implements GLSurfaceView.Renderer {
        int program, skyProgram;
        int[] textures = new int[T_COUNT];
        Geom staticGeom = new Geom();
        final Map<Integer, FloatBuffer> staticBufs = new HashMap<>();
        final Map<Integer, Integer> staticCounts = new HashMap<>();
        final List<Box> colliders = new ArrayList<>();
        final float[][] traffic = new float[10][5]; // x,z,speed,type(0 car,1 cng,2 rickshaw),dir
        float playerX = -3, playerZ = 0, yaw = 0, walkPhase = 0, moving = 0;
        long lastTime; double timeSec = 0;
        final float[] proj = new float[16], view = new float[16], mvp = new float[16], model = new float[16];

        void buildScene() {
            Geom g = staticGeom;
            Random rnd = new Random(7);
            // ground / road / footpaths
            g.ground(T_DIRT, 9, -0.02f, 100, 110, 260, 9, WHITE, 1);
            g.ground(T_ASPHALT, 14, 0.02f, 100, 28, 240, 7, WHITE, 1);
            g.ground(T_CONCRETE, -5, 0.12f, 100, 10, 240, 5, WHITE, 1);
            g.ground(T_CONCRETE, 33, 0.12f, 100, 10, 240, 5, WHITE, 1);
            // lane markings (worn)
            float[] worn = col(.92f, .92f, .88f), yellow = col(.95f, .78f, .25f);
            for (int z = -20; z < 220; z += 6) {
                g.ground(T_WHITE, 7, 0.05f, z, .22f, 3, 1, worn, .85f);
                g.ground(T_WHITE, 21, 0.05f, z, .22f, 3, 1, worn, .85f);
                g.ground(T_WHITE, 14, 0.05f, z + 3, .25f, 2.4f, 1, yellow, .8f);
            }
            // zebra crossings near gate + start
            for (int cz : new int[]{52, 68, 6}) {
                for (int i = 0; i < 9; i++)
                    g.ground(T_WHITE, 2.5f + i * 2.9f, 0.06f, cz, 1.7f, 3.4f, 1, worn, .9f);
            }
            // curbs + divider with plants
            for (int z = -20; z < 220; z += 2) {
                float[] c = ((z / 2) % 2 == 0) ? WHITE : col(.08f, .08f, .09f);
                g.boxC(0, .22f, z, .45f, .44f, 2, c);
                g.boxC(28, .22f, z, .45f, .44f, 2, c);
                g.box(T_CONCRETE, T_CONCRETE, 14, .32f, z, 1.1f, .64f, 2, c, 1, 1);
                if (z % 8 == 0) g.sphere(T_FOLIAGE, 14, .95f, z, 1.1f, .8f, 1.1f, WHITE, 1);
            }
            // buildings both sides
            int[] facades = {T_FACADE0, T_FACADE1, T_FACADE2, T_FACADE3};
            for (int z = -10; z < 210; z += 12) {
                for (int side : new int[]{-1, 1}) {
                    float x = side < 0 ? -15.5f : 43.5f;
                    float face = x - side * 5; // street-facing wall x
                    float h = 11 + rnd.nextFloat() * 11;
                    int fac = facades[rnd.nextInt(4)];
                    boolean brickSide = rnd.nextInt(4) == 0;
                    g.box(fac, T_ROOF, x, h / 2, z, 10, h, 11, WHITE, 1, 1);
                    if (brickSide) // exposed brick side wall overlay
                        g.box(T_BRICK, T_ROOF, x, h / 2, z + 5.53f, 10.06f, h, .12f, WHITE, 2.2f, h / 4);
                    colliders.add(new Box(x, z, 10, 11));
                    // parapet + rooftop water tank / stair room
                    g.boxC(x, h + .35f, z, 10.3f, .7f, 11.3f, col(.72f, .7f, .66f));
                    g.cyl(T_WHITE, x + (rnd.nextFloat() - .5f) * 4, h + 1.5f, z + (rnd.nextFloat() - .5f) * 5,
                            1.1f, 1.8f, col(.12f, .12f, .14f), false);
                    g.box(T_BRICK, T_ROOF, x - side * 2.5f, h + 1.2f, z - 3, 3.4f, 2.4f, 3.4f, WHITE, 1, .7f);
                    // balconies on street face
                    float bx = face - side * .85f;
                    for (float y = 6.2f; y < h - 1.5f; y += 3.4f) {
                        for (int k = -1; k <= 1; k++) {
                            float bz = z + k * 3.6f;
                            g.box(T_CONCRETE, T_CONCRETE, bx, y - 1.25f, bz, 1.7f, .18f, 3.1f, WHITE, 1, 1);
                            float[] rail = col(.25f, .27f, .3f);
                            g.boxC(bx - side * .8f, y - .55f, bz, .07f, 1.25f, 3.1f, rail);
                            g.boxC(bx, y - .55f, bz - 1.52f, 1.6f, 1.25f, .07f, rail);
                            g.boxC(bx, y - .55f, bz + 1.52f, 1.6f, 1.25f, .07f, rail);
                            if (rnd.nextInt(3) == 0) // hanging clothes
                                g.boxC(bx - side * .82f, y - .75f, bz + (rnd.nextFloat() - .5f),
                                        .05f, .85f, .8f,
                                        col(.3f + rnd.nextFloat() * .6f, .3f + rnd.nextFloat() * .5f, .4f + rnd.nextFloat() * .5f));
                            if (rnd.nextInt(4) == 0) // plant pot
                                g.sphere(T_FOLIAGE, bx - side * .5f, y - .85f, bz + 1.1f, .55f, .55f, .55f, WHITE, 1);
                        }
                    }
                    // shop awning
                    float[][] awns = {col(.75f,.16f,.14f), col(.1f,.5f,.3f), col(.1f,.3f,.7f), col(.9f,.55f,.12f)};
                    float[] awn = awns[rnd.nextInt(4)];
                    g.quad(T_WHITE,
                            new float[]{face, 4.6f, z - 5.2f}, new float[]{face, 4.6f, z + 5.2f},
                            new float[]{face - side * 2.4f, 3.9f, z + 5.2f}, new float[]{face - side * 2.4f, 3.9f, z - 5.2f},
                            0, 0, 6, 1, awn, .95f, 1);
                    g.shadow(x - side * 2, z, 15, 13, .20f);
                    // tree on footpath
                    float tx = side < 0 ? -7.5f : 35.5f, tz = z + 6;
                    tree(g, tx, tz, 0.9f + rnd.nextFloat() * .45f, rnd);
                    g.shadow(tx, tz, 5.5f, 5.5f, .32f);
                    // street light on divider
                    if ((z / 12) % 2 == 0) {
                        float[] pole = col(.32f, .34f, .37f);
                        g.cyl(T_WHITE, 14, 4.2f, z + 3, .13f, 8.4f, pole, false);
                        g.beam(new float[]{14, 8.3f, z + 3}, new float[]{10.8f, 8.55f, z + 3}, .14f, pole);
                        g.beam(new float[]{14, 8.3f, z + 3}, new float[]{17.2f, 8.55f, z + 3}, .14f, pole);
                        g.boxC(10.6f, 8.5f, z + 3, 1.1f, .16f, .4f, col(1f, .95f, .8f));
                        g.boxC(17.4f, 8.5f, z + 3, 1.1f, .16f, .4f, col(1f, .95f, .8f));
                    }
                }
            }
            // electric poles + sagging wires both sides
            for (int side : new int[]{-1, 1}) {
                float px = side < 0 ? -9.3f : 37.3f;
                float[] pole = col(.4f, .38f, .36f), wire = col(.05f, .05f, .06f);
                for (int z = -14; z < 214; z += 24) {
                    g.cyl(T_CONCRETE, px, 4.5f, z, .17f, 9, pole, false);
                    g.boxC(px, 8.4f, z, 2.4f, .16f, .16f, pole);
                    g.boxC(px, 7.6f, z, 1.8f, .14f, .14f, pole);
                    if (z + 24 < 220) {
                        for (float[] off : new float[][]{{-.95f, 8.45f}, {0, 8.6f}, {.95f, 8.45f}, {-.7f, 7.65f}, {.7f, 7.65f}}) {
                            float prevZ = z, prevY = off[1];
                            for (int s = 1; s <= 4; s++) {
                                float zz = z + 24f * s / 4;
                                float yy = off[1] - (float) Math.sin(Math.PI * s / 4) * .85f;
                                g.beam(new float[]{px + off[0], prevY, prevZ}, new float[]{px + off[0], yy, zz}, .045f, wire);
                                prevZ = zz; prevY = yy;
                            }
                        }
                    }
                }
            }
            // CUMILLA gate
            g.box(T_STONE, T_STONE, -1, 5, 60, 1.8f, 10, 1.8f, WHITE, 1, 3);
            g.box(T_STONE, T_STONE, 29, 5, 60, 1.8f, 10, 1.8f, WHITE, 1, 3);
            g.boxC(-1, 10.3f, 60, 2.6f, .7f, 2.6f, col(.16f, .5f, .3f));
            g.boxC(29, 10.3f, 60, 2.6f, .7f, 2.6f, col(.16f, .5f, .3f));
            g.box(T_WHITE, T_WHITE, 14, 9.2f, 60, 32, 2.8f, 1.1f, col(.1f, .36f, .22f), 1, 1);
            g.quad(T_GATE, new float[]{-1.6f, 10.55f, 59.4f}, new float[]{29.6f, 10.55f, 59.4f},
                    new float[]{29.6f, 7.85f, 59.4f}, new float[]{-1.6f, 7.85f, 59.4f},
                    0, 0, 1, 1, WHITE, 1, 1);
            g.quad(T_GATE, new float[]{29.6f, 10.55f, 60.6f}, new float[]{-1.6f, 10.55f, 60.6f},
                    new float[]{-1.6f, 7.85f, 60.6f}, new float[]{29.6f, 7.85f, 60.6f},
                    0, 0, 1, 1, WHITE, 1, 1);
            colliders.add(new Box(-1, 60, 1.8f, 1.8f));
            colliders.add(new Box(29, 60, 1.8f, 1.8f));
            // flags on gate
            for (float fx : new float[]{-1, 14, 29}) {
                g.cyl(T_WHITE, fx, 12.2f, 60, .05f, 3.4f, col(.8f, .8f, .82f), false);
                g.boxC(fx + .75f, 13.35f, 60, 1.5f, .9f, .05f, col(.02f, .42f, .25f));
                g.cyl(T_WHITE, fx + .62f, 13.35f, 60, .3f, .07f, col(.85f, .16f, .2f), false);
            }
            // dab van + umbrella + tea stall
            dabVan(g, -7, 8);
            teaStall(g, -8.2f, 30);
            teaStall(g, 36.2f, 84);
            // billboards
            billboard(g, -9.5f, 44, "রসমালাই", "CUMILLA SWEETS", col(.65f, .12f, .3f));
            billboard(g, 37.5f, 118, "মোবাইল বাজার", "MOBILE BAZAR", col(.08f, .3f, .65f));
            // parked rickshaws
            rickshaw(g, -2.2f, 20, 0, col(.8f, .5f, .1f));
            rickshaw(g, 30.2f, 96, 180, col(.15f, .55f, .5f));
            // distant skyline silhouettes in fog
            for (int i = 0; i < 26; i++) {
                float sx = -70 + rnd.nextFloat() * 170, sz = 235 + rnd.nextFloat() * 40;
                float sh = 18 + rnd.nextFloat() * 30;
                g.boxC(sx, sh / 2, sz, 12 + rnd.nextFloat() * 14, sh, 12, col(.62f, .7f, .8f));
            }
            for (Map.Entry<Integer, List<Float>> e : g.batches.entrySet()) {
                List<Float> v = e.getValue();
                FloatBuffer buf = ByteBuffer.allocateDirect(v.size() * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
                for (float f : v) buf.put(f);
                buf.position(0);
                staticBufs.put(e.getKey(), buf);
                staticCounts.put(e.getKey(), v.size() / 9);
            }
            // traffic: cars + CNG + rickshaw, both directions
            float[][] tdef = {
                {3.5f, 14, 8, 0, 1}, {10.5f, 70, 10, 1, 1}, {3.5f, 130, 7, 1, 1},
                {10.5f, 180, 11, 0, 1}, {17.5f, 40, 9, 0, -1}, {24.5f, 110, 8, 1, -1},
                {17.5f, 165, 10, 1, -1}, {24.5f, 200, 7, 0, -1},
                {1.8f, 90, 3.2f, 2, 1}, {26.2f, 150, 3.0f, 2, -1}};
            for (int i = 0; i < 10; i++) System.arraycopy(tdef[i], 0, traffic[i], 0, 5);
        }

        void tree(Geom g, float x, float z, float s, Random rnd) {
            g.cyl(T_TRUNK, x, 1.9f * s, z, .26f * s, 3.8f * s, WHITE, false);
            g.beam(new float[]{x, 3.4f * s, z}, new float[]{x - 1.1f * s, 4.6f * s, z + .4f}, .2f, col(.36f, .25f, .15f));
            g.beam(new float[]{x, 3.6f * s, z}, new float[]{x + 1.2f * s, 4.8f * s, z - .3f}, .18f, col(.36f, .25f, .15f));
            float[][] blobs = {{0, 5.6f, 0, 4.6f}, {-1.5f, 4.9f, .5f, 3.2f}, {1.5f, 5.1f, -.4f, 3.4f},
                    {-.6f, 6.6f, -.7f, 3.0f}, {.8f, 6.4f, .8f, 2.8f}, {0, 4.6f, 1.3f, 2.6f}};
            for (float[] bl : blobs) {
                float tint = .85f + rnd.nextFloat() * .3f;
                g.sphere(T_FOLIAGE, x + bl[0] * s, bl[1] * s, z + bl[2] * s,
                        bl[3] * s, bl[3] * .78f * s, bl[3] * s, col(tint, tint, tint), 1);
            }
            g.box(T_CONCRETE, T_DIRT, x, .3f, z, 1.7f, .6f, 1.7f, WHITE, 1, 1); // planter
        }
        void dabVan(Geom g, float x, float z) {
            g.box(T_WOOD, T_WOOD, x, 1.0f, z, 2.6f, .18f, 1.7f, WHITE, 1, 1);
            g.boxC(x - 1.1f, .45f, z - .65f, .14f, .9f, .14f, col(.3f, .2f, .12f));
            g.boxC(x + 1.1f, .45f, z - .65f, .14f, .9f, .14f, col(.3f, .2f, .12f));
            g.cyl(T_WHITE, x - .8f, .42f, z + .85f, .42f, .12f, col(.1f, .1f, .1f), true);
            g.cyl(T_WHITE, x + .8f, .42f, z + .85f, .42f, .12f, col(.1f, .1f, .1f), true);
            Random rnd = new Random(5);
            for (int i = 0; i < 16; i++)
                g.sphere(T_WHITE, x - 1 + (i % 5) * .5f, 1.35f + (i / 10) * .42f, z - .5f + (i / 5 % 2) * .55f,
                        .48f, .5f, .48f, col(.25f + rnd.nextFloat() * .15f, .55f, .22f), 1);
            g.cyl(T_WHITE, x, 2.3f, z, .05f, 2.6f, col(.5f, .5f, .52f), false);
            g.cone(T_WHITE, x, 3.35f, z, 1.9f, .55f, col(.85f, .16f, .14f));
            g.shadow(x, z, 4.2f, 3.4f, .3f);
            colliders.add(new Box(x, z, 2.8f, 2));
        }
        void teaStall(Geom g, float x, float z) {
            g.box(T_WOOD, T_WOOD, x, 1.05f, z, 2.4f, 1.1f, 1.4f, WHITE, 1, 1);
            for (float dx : new float[]{-1.15f, 1.15f})
                for (float dz : new float[]{-0.65f, 0.65f})
                    g.cyl(T_TRUNK, x + dx, 1.5f, z + dz, .06f, 3, WHITE, false);
            g.boxC(x, 3.05f, z, 3.1f, .1f, 2.1f, col(.12f, .45f, .62f)); // tin roof
            g.cyl(T_WHITE, x - .7f, 1.85f, z, .28f, .5f, col(.75f, .76f, .78f), false); // kettle
            for (int i = 0; i < 5; i++)
                g.cyl(T_WHITE, x + .1f + i * .28f, 1.72f, z + .35f, .07f, .22f, col(.95f, .93f, .88f), false);
            g.shadow(x, z, 4, 3, .3f);
            colliders.add(new Box(x, z, 2.6f, 1.8f));
        }
        void billboard(Geom g, float x, float z, String bn, String en, float[] bg) {
            g.cyl(T_WHITE, x, 3.4f, z, .16f, 6.8f, col(.35f, .37f, .4f), false);
            g.boxC(x, 7.6f, z, .25f, 2.6f, 6.4f, bg);
            g.shadow(x, z, 3, 7, .25f);
        }
        void rickshaw(Geom g, float x, float z, float rot, float[] c) {
            // simple parked rickshaw (static); moving one drawn dynamic with same parts fn
            Geom tmp = new Geom();
            rickshawParts(tmp, c);
            mergeTransformed(g, tmp, x, z, rot);
            g.shadow(x, z, 2.2f, 3.4f, .3f);
        }
        void mergeTransformed(Geom dst, Geom src, float tx, float tz, float rotDeg) {
            double r = Math.toRadians(rotDeg);
            float cos = (float) Math.cos(r), sin = (float) Math.sin(r);
            for (Map.Entry<Integer, List<Float>> e : src.batches.entrySet()) {
                List<Float> out = dst.list(e.getKey());
                List<Float> in = e.getValue();
                for (int i = 0; i < in.size(); i += 9) {
                    float px = in.get(i), py = in.get(i + 1), pz = in.get(i + 2);
                    out.add(tx + px * cos + pz * sin);
                    out.add(py);
                    out.add(tz - px * sin + pz * cos);
                    for (int k = 3; k < 9; k++) out.add(in.get(i + k));
                }
            }
        }
        void rickshawParts(Geom g, float[] c) {
            g.boxC(0, .95f, -.55f, 1.25f, .55f, .95f, c); // seat box
            g.boxC(0, 1.5f, -1.0f, 1.25f, .75f, .14f, c); // backrest
            g.cone(T_WHITE, 0, 1.85f, -.6f, .95f, .5f, col(.9f, .75f, .2f)); // hood
            g.beam(new float[]{0, .75f, .1f}, new float[]{0, 1.05f, 1.15f}, .07f, col(.2f, .2f, .22f));
            g.boxC(0, .62f, .55f, .5f, .4f, .7f, col(.15f, .15f, .17f));
            g.cyl(T_WHITE, -.62f, .42f, -.75f, .42f, .09f, col(.08f, .08f, .09f), true);
            g.cyl(T_WHITE, .62f, .42f, -.75f, .42f, .09f, col(.08f, .08f, .09f), true);
            g.cyl(T_WHITE, 0, .42f, 1.25f, .42f, .09f, col(.08f, .08f, .09f), true);
            g.boxC(-.35f, 1.12f, 1.05f, .5f, .07f, .07f, col(.6f, .62f, .65f));
            g.boxC(.35f, 1.12f, 1.05f, .5f, .07f, .07f, col(.6f, .62f, .65f));
        }

        // ---------- dynamic models ----------
        void wheel(Geom g, float x, float y, float z, float r) {
            g.cyl(T_WHITE, x, y, z, r, .24f, col(.07f, .07f, .08f), true);
            g.cyl(T_WHITE, x, y, z, r * .52f, .27f, col(.72f, .74f, .77f), true);
            g.cyl(T_WHITE, x, y, z, r * .2f, .3f, col(.3f, .31f, .34f), true);
        }
        void carParts(Geom g, float[] body) {
            float[] glass = col(.16f, .28f, .38f), dark = col(.1f, .1f, .12f);
            g.boxC(0, .62f, 0, 1.86f, .62f, 4.5f, body);            // lower body
            g.boxC(0, .98f, 1.55f, 1.8f, .3f, 1.3f, body);          // bonnet slope block
            g.boxC(0, 1.28f, -.25f, 1.66f, .72f, 2.3f, glass);      // cabin glass
            g.boxC(0, 1.68f, -.3f, 1.72f, .12f, 2.0f, body);        // roof
            g.quad(T_WHITE, new float[]{-0.8f, 1.62f, .72f}, new float[]{0.8f, 1.62f, .72f},
                    new float[]{0.86f, 1.05f, 1.28f}, new float[]{-0.86f, 1.05f, 1.28f},
                    0, 0, 1, 1, col(.35f, .55f, .7f), 1, .92f);     // windshield
            g.boxC(0, .42f, 2.28f, 1.9f, .34f, .14f, dark);         // front bumper
            g.boxC(0, .42f, -2.28f, 1.9f, .34f, .14f, dark);
            g.boxC(0, .72f, 2.27f, .95f, .3f, .08f, col(.16f, .17f, .2f)); // grille
            g.boxC(-.66f, .78f, 2.27f, .42f, .2f, .08f, col(1f, .96f, .82f)); // headlights
            g.boxC(.66f, .78f, 2.27f, .42f, .2f, .08f, col(1f, .96f, .82f));
            g.boxC(-.66f, .8f, -2.27f, .44f, .18f, .08f, col(.8f, .12f, .14f)); // tail
            g.boxC(.66f, .8f, -2.27f, .44f, .18f, .08f, col(.8f, .12f, .14f));
            g.boxC(0, .5f, 2.36f, .62f, .3f, .04f, WHITE);          // plate
            g.boxC(0, .62f, -2.36f, .62f, .3f, .04f, WHITE);
            g.boxC(-1.02f, 1.32f, .75f, .22f, .16f, .1f, body);     // mirrors
            g.boxC(1.02f, 1.32f, .75f, .22f, .16f, .1f, body);
            g.boxC(-.94f, .95f, -.1f, .04f, .07f, .34f, dark);      // handles
            g.boxC(.94f, .95f, -.1f, .04f, .07f, .34f, dark);
            wheel(g, -.88f, .38f, 1.5f, .38f); wheel(g, .88f, .38f, 1.5f, .38f);
            wheel(g, -.88f, .38f, -1.5f, .38f); wheel(g, .88f, .38f, -1.5f, .38f);
        }
        void cngParts(Geom g) {
            float[] green = col(.05f, .52f, .24f), dark = col(.09f, .1f, .11f);
            g.boxC(0, .72f, -.25f, 1.42f, .85f, 2.15f, green);      // rear body
            g.boxC(0, .62f, 1.05f, 1.15f, .7f, .85f, green);        // front cowl
            g.boxC(0, 1.5f, -.35f, 1.46f, .14f, 2.2f, dark);        // canopy roof
            g.boxC(-.7f, 1.18f, -.35f, .08f, .62f, 2.1f, dark);     // canopy sides
            g.boxC(.7f, 1.18f, -.35f, .08f, .62f, 2.1f, dark);
            g.boxC(0, 1.18f, -1.42f, 1.46f, .66f, .08f, dark);
            g.quad(T_WHITE, new float[]{-0.55f, 1.55f, .62f}, new float[]{0.55f, 1.55f, .62f},
                    new float[]{0.58f, .95f, .95f}, new float[]{-0.58f, .95f, .95f},
                    0, 0, 1, 1, col(.4f, .6f, .74f), 1, .9f);       // windshield
            g.boxC(0, .95f, -.95f, 1.2f, .5f, .5f, col(.35f, .2f, .14f)); // passenger seat
            g.sphere(T_WHITE, 0, 1.32f, .25f, .42f, .48f, .42f, col(.62f, .44f, .32f), 1); // driver head
            g.boxC(0, .92f, .25f, .62f, .55f, .4f, col(.75f, .72f, .66f)); // driver body
            g.cyl(T_WHITE, -.48f, .82f, 1.32f, .13f, .1f, col(1f, .95f, .8f), true); // headlight
            g.boxC(0, .55f, -1.36f, .7f, .42f, .06f, col(.14f, .15f, .17f)); // rear grille
            g.boxC(0, .32f, -1.38f, .56f, .26f, .04f, col(.98f, .82f, .2f)); // plate
            g.boxC(-.82f, 1.28f, .7f, .2f, .14f, .08f, dark);
            g.boxC(.82f, 1.28f, .7f, .2f, .14f, .08f, dark);
            wheel(g, -.68f, .34f, -1.05f, .34f); wheel(g, .68f, .34f, -1.05f, .34f);
            wheel(g, 0, .34f, 1.28f, .34f);
        }
        // limb: box from pivot, rotated around X by angleDeg (walk swing)
        void limb(Geom g, float px, float py, float pz, float w, float len, float d,
                  float angleDeg, int tex, float[] c) {
            double r = Math.toRadians(angleDeg);
            float dy = (float) -Math.cos(r) * len / 2, dz = (float) Math.sin(r) * len / 2;
            // approximate rotated box with 3 stacked segments
            for (int i = 0; i < 3; i++) {
                float t = (i + .5f) / 3;
                g.box(tex, tex, px, py + dy * 2 * t, pz + dz * 2 * t, w, len / 3 + .03f, d, c, 1, 1);
            }
        }
        void playerParts(Geom g) {
            float swing = (float) Math.sin(walkPhase) * 34 * moving;
            float bob = Math.abs((float) Math.sin(walkPhase)) * .07f * moving;
            float[] skin = col(.66f, .47f, .34f), jeans = col(.16f, .22f, .38f),
                    shoe = col(.92f, .92f, .94f), hair = col(.07f, .06f, .06f);
            float hipY = .92f + bob;
            // legs + shoes
            limb(g, -.13f, hipY, 0, .17f, .86f, .2f, swing, T_WHITE, jeans);
            limb(g, .13f, hipY, 0, .17f, .86f, .2f, -swing, T_WHITE, jeans);
            double r1 = Math.toRadians(swing), r2 = Math.toRadians(-swing);
            g.boxC(-.13f, .07f + Math.max(0, (float) Math.sin(walkPhase)) * .12f * moving,
                    (float) Math.sin(r1) * .86f + .07f, .19f, .13f, .34f, shoe);
            g.boxC(.13f, .07f + Math.max(0, -(float) Math.sin(walkPhase)) * .12f * moving,
                    (float) Math.sin(r2) * .86f + .07f, .19f, .13f, .34f, shoe);
            // torso (shirt texture), slight lean when moving
            g.box(T_SHIRT, T_SHIRT, 0, hipY + .34f, .03f * moving, .46f, .66f, .26f, WHITE, 1, 1);
            g.boxC(0, hipY + .02f, 0, .44f, .14f, .27f, col(.12f, .12f, .14f)); // belt
            // arms: sleeve + forearm skin, opposite swing
            limb(g, -.31f, hipY + .6f, 0, .14f, .34f, .16f, -swing * .8f, T_SHIRT, WHITE);
            limb(g, .31f, hipY + .6f, 0, .14f, .34f, .16f, swing * .8f, T_SHIRT, WHITE);
            double ra1 = Math.toRadians(-swing * .8f), ra2 = Math.toRadians(swing * .8f);
            limb(g, -.31f, hipY + .6f - (float) Math.cos(ra1) * .34f, (float) Math.sin(ra1) * .34f,
                    .12f, .36f, .13f, -swing * .8f - 8, T_WHITE, skin);
            limb(g, .31f, hipY + .6f - (float) Math.cos(ra2) * .34f, (float) Math.sin(ra2) * .34f,
                    .12f, .36f, .13f, swing * .8f - 8, T_WHITE, skin);
            // neck + head + hair + ears
            g.cyl(T_WHITE, 0, hipY + .72f, 0, .07f, .16f, skin, false);
            float headY = hipY + .94f;
            g.sphere(T_WHITE, 0, headY, 0, .34f, .42f, .36f, skin, 1);
            g.sphere(T_WHITE, 0, headY + .07f, -.035f, .37f, .36f, .39f, hair, 1);
            g.sphere(T_WHITE, -.18f, headY, 0, .07f, .11f, .07f, skin, 1);
            g.sphere(T_WHITE, .18f, headY, 0, .07f, .11f, .07f, skin, 1);
        }

        // ---------- GL ----------
        int compile(int type, String src) {
            int s = GLES20.glCreateShader(type);
            GLES20.glShaderSource(s, src); GLES20.glCompileShader(s); return s;
        }
        int makeProgram(String vs, String fs) {
            int p = GLES20.glCreateProgram();
            GLES20.glAttachShader(p, compile(GLES20.GL_VERTEX_SHADER, vs));
            GLES20.glAttachShader(p, compile(GLES20.GL_FRAGMENT_SHADER, fs));
            GLES20.glLinkProgram(p); return p;
        }
        int upload(Bitmap bmp, boolean repeat) {
            int[] t = new int[1];
            GLES20.glGenTextures(1, t, 0);
            GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, t[0]);
            GLES20.glTexParameteri(GLES20.GL_TEXTURE_2D, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR_MIPMAP_LINEAR);
            GLES20.glTexParameteri(GLES20.GL_TEXTURE_2D, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR);
            int wrap = repeat ? GLES20.GL_REPEAT : GLES20.GL_CLAMP_TO_EDGE;
            GLES20.glTexParameteri(GLES20.GL_TEXTURE_2D, GLES20.GL_TEXTURE_WRAP_S, wrap);
            GLES20.glTexParameteri(GLES20.GL_TEXTURE_2D, GLES20.GL_TEXTURE_WRAP_T, wrap);
            GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, bmp, 0);
            GLES20.glGenerateMipmap(GLES20.GL_TEXTURE_2D);
            bmp.recycle();
            return t[0];
        }
        @Override public void onSurfaceCreated(GL10 gl, EGLConfig cfg) {
            GLES20.glClearColor(.72f, .84f, .94f, 1);
            GLES20.glEnable(GLES20.GL_DEPTH_TEST);
            GLES20.glEnable(GLES20.GL_BLEND);
            GLES20.glBlendFunc(GLES20.GL_SRC_ALPHA, GLES20.GL_ONE_MINUS_SRC_ALPHA);
            program = makeProgram(
                "attribute vec3 aPos; attribute vec2 aUv; attribute vec4 aCol;" +
                "uniform mat4 uMVP; uniform mat4 uMV; varying vec2 vUv; varying vec4 vCol; varying float vDist;" +
                "void main(){ vUv=aUv; vCol=aCol; vec4 mv=uMV*vec4(aPos,1.0); vDist=-mv.z;" +
                " gl_Position=uMVP*vec4(aPos,1.0); }",
                "precision mediump float; varying vec2 vUv; varying vec4 vCol; varying float vDist;" +
                "uniform sampler2D uTex;" +
                "void main(){ vec4 t=texture2D(uTex,vUv)*vCol;" +
                " float f=smoothstep(55.0,215.0,vDist);" +
                " t.rgb=mix(t.rgb, vec3(0.72,0.84,0.94), f*0.82);" +
                " gl_FragColor=t; }");
            skyProgram = makeProgram(
                "attribute vec2 aPos; varying vec2 vP;" +
                "void main(){ vP=aPos; gl_Position=vec4(aPos,0.999,1.0); }",
                "precision mediump float; varying vec2 vP;" +
                "void main(){ float h=vP.y*0.5+0.5;" +
                " vec3 c=mix(vec3(0.86,0.92,0.97), vec3(0.30,0.58,0.88), pow(h,0.75));" +
                " vec2 sun=vec2(0.55,0.62); float d=distance(vP,sun);" +
                " c+=vec3(1.0,0.92,0.72)*pow(max(0.0,1.0-d),6.0)*0.55;" +
                " c+=vec3(1.0,0.97,0.88)*smoothstep(0.075,0.055,d);" +
                " gl_FragColor=vec4(c,1.0); }");
            Bitmap white = Bitmap.createBitmap(4, 4, Bitmap.Config.ARGB_8888);
            white.eraseColor(Color.WHITE);
            textures[T_WHITE] = upload(white, true);
            textures[T_ASPHALT] = upload(texAsphalt(), true);
            textures[T_CONCRETE] = upload(texConcrete(), true);
            textures[T_DIRT] = upload(texDirt(), true);
            textures[T_FACADE0] = upload(texFacade(Color.rgb(232, 222, 200), Color.rgb(196, 182, 158),
                    "কুমিল্লা হোটেল", "CUMILLA HOTEL", Color.rgb(178, 34, 44), 201), false);
            textures[T_FACADE1] = upload(texFacade(Color.rgb(214, 228, 234), Color.rgb(170, 192, 204),
                    "রসমালাই ঘর", "ROSMALAI GHOR", Color.rgb(16, 110, 62), 202), false);
            textures[T_FACADE2] = upload(texFacade(Color.rgb(238, 214, 196), Color.rgb(206, 178, 150),
                    "মোবাইল সেন্টার", "MOBILE CENTER", Color.rgb(24, 70, 160), 203), false);
            textures[T_FACADE3] = upload(texFacade(Color.rgb(226, 232, 214), Color.rgb(188, 200, 172),
                    "ফার্মেসি ও বই ঘর", "PHARMACY & BOOKS", Color.rgb(96, 44, 140), 204), false);
            textures[T_BRICK] = upload(texBrick(), true);
            textures[T_ROOF] = upload(texRoof(), true);
            textures[T_FOLIAGE] = upload(texFoliage(), true);
            textures[T_TRUNK] = upload(texTrunk(), true);
            textures[T_STONE] = upload(texStone(), true);
            textures[T_GATE] = upload(texGate(), false);
            textures[T_CLOUD] = upload(texCloud(), false);
            textures[T_WOOD] = upload(texWood(), true);
            textures[T_SHIRT] = upload(texShirt(), false);
            if (staticBufs.isEmpty()) buildScene();
            lastTime = System.nanoTime();
        }
        @Override public void onSurfaceChanged(GL10 gl, int w, int h) {
            GLES20.glViewport(0, 0, w, h);
            Matrix.perspectiveM(proj, 0, 62, (float) w / h, 0.1f, 420);
            Matrix.scaleM(proj, 0, -1, 1, 1); // +x screen-right like Unity script
        }
        void drawGeom(Map<Integer, FloatBuffer> bufs, Map<Integer, Integer> counts, float[] mvpM, float[] mvM) {
            GLES20.glUseProgram(program);
            int aPos = GLES20.glGetAttribLocation(program, "aPos");
            int aUv = GLES20.glGetAttribLocation(program, "aUv");
            int aCol = GLES20.glGetAttribLocation(program, "aCol");
            GLES20.glUniformMatrix4fv(GLES20.glGetUniformLocation(program, "uMVP"), 1, false, mvpM, 0);
            GLES20.glUniformMatrix4fv(GLES20.glGetUniformLocation(program, "uMV"), 1, false, mvM, 0);
            GLES20.glUniform1i(GLES20.glGetUniformLocation(program, "uTex"), 0);
            GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
            for (Map.Entry<Integer, FloatBuffer> e : bufs.entrySet()) {
                FloatBuffer buf = e.getValue();
                GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, textures[e.getKey()]);
                buf.position(0);
                GLES20.glEnableVertexAttribArray(aPos);
                GLES20.glVertexAttribPointer(aPos, 3, GLES20.GL_FLOAT, false, 36, buf);
                buf.position(3);
                GLES20.glEnableVertexAttribArray(aUv);
                GLES20.glVertexAttribPointer(aUv, 2, GLES20.GL_FLOAT, false, 36, buf);
                buf.position(5);
                GLES20.glEnableVertexAttribArray(aCol);
                GLES20.glVertexAttribPointer(aCol, 4, GLES20.GL_FLOAT, false, 36, buf);
                GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, counts.get(e.getKey()));
            }
            GLES20.glDisableVertexAttribArray(aPos);
            GLES20.glDisableVertexAttribArray(aUv);
            GLES20.glDisableVertexAttribArray(aCol);
        }
        void drawDynamic(Geom g, float tx, float tz, float rotY) {
            Map<Integer, FloatBuffer> bufs = new HashMap<>();
            Map<Integer, Integer> counts = new HashMap<>();
            for (Map.Entry<Integer, List<Float>> e : g.batches.entrySet()) {
                List<Float> v = e.getValue();
                FloatBuffer buf = ByteBuffer.allocateDirect(v.size() * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
                for (float f : v) buf.put(f);
                buf.position(0);
                bufs.put(e.getKey(), buf);
                counts.put(e.getKey(), v.size() / 9);
            }
            Matrix.setIdentityM(model, 0);
            Matrix.translateM(model, 0, tx, 0, tz);
            Matrix.rotateM(model, 0, rotY, 0, 1, 0);
            float[] m2 = new float[16], mv2 = new float[16];
            Matrix.multiplyMM(m2, 0, mvp, 0, model, 0);
            Matrix.multiplyMM(mv2, 0, view, 0, model, 0);
            drawGeom(bufs, counts, m2, mv2);
        }
        void drawSkyAndClouds() {
            GLES20.glDisable(GLES20.GL_DEPTH_TEST);
            GLES20.glDepthMask(false);
            float[] quad = {-1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1};
            FloatBuffer buf = ByteBuffer.allocateDirect(quad.length * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
            buf.put(quad); buf.position(0);
            GLES20.glUseProgram(skyProgram);
            int aPos = GLES20.glGetAttribLocation(skyProgram, "aPos");
            GLES20.glEnableVertexAttribArray(aPos);
            GLES20.glVertexAttribPointer(aPos, 2, GLES20.GL_FLOAT, false, 8, buf);
            GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, 6);
            GLES20.glDisableVertexAttribArray(aPos);
            GLES20.glDepthMask(true);
            GLES20.glEnable(GLES20.GL_DEPTH_TEST);
            // drifting cloud billboards far ahead / sides
            Geom cg = new Geom();
            float drift = (float) (timeSec * 0.7 % 60);
            float[][] clouds = {{-40 + drift, 46, 190, 70}, {30 + drift * .6f, 54, 230, 90},
                    {-70 + drift * .4f, 58, 120, 60}, {70, 50, 150, 64}, {0 + drift, 62, 280, 110}};
            for (float[] cl : clouds) {
                cg.quad(T_CLOUD,
                        new float[]{cl[0] - cl[3]/2, cl[1] + cl[3]/5, cl[2]},
                        new float[]{cl[0] + cl[3]/2, cl[1] + cl[3]/5, cl[2]},
                        new float[]{cl[0] + cl[3]/2, cl[1] - cl[3]/5, cl[2]},
                        new float[]{cl[0] - cl[3]/2, cl[1] - cl[3]/5, cl[2]},
                        0, 0, 1, 1, WHITE, 1, .95f);
            }
            GLES20.glDepthMask(false);
            drawDynamic(cg, 0, 0, 0);
            GLES20.glDepthMask(true);
        }
        @Override public void onDrawFrame(GL10 gl) {
            long now = System.nanoTime();
            float dt = Math.min(0.05f, (now - lastTime) / 1e9f);
            lastTime = now; timeSec += dt;
            float mx = Input.moveX, my = Input.moveY;
            yaw += mx * 110 * dt;
            double rad = Math.toRadians(yaw);
            float fx = (float) Math.sin(rad), fz = (float) Math.cos(rad);
            float speed = my * 6.5f;
            float nx = playerX + fx * speed * dt;
            float nz = playerZ + fz * speed * dt;
            boolean blocked = false;
            for (Box c : colliders) {
                if (Math.abs(nx - c.x) < c.w / 2 + .4f && Math.abs(nz - c.z) < c.d / 2 + .4f) { blocked = true; break; }
            }
            if (!blocked && my != 0) { playerX = nx; playerZ = nz; }
            playerX = Math.max(-9.5f, Math.min(37.5f, playerX));
            playerZ = Math.max(-18, Math.min(215, playerZ));
            float targetMoving = Math.min(1, Math.abs(my) * 1.4f);
            moving += (targetMoving - moving) * Math.min(1, dt * 8);
            walkPhase += dt * 9.5f * moving * (my < 0 ? -1 : 1);
            for (int i = 0; i < traffic.length; i++) {
                traffic[i][1] += traffic[i][2] * traffic[i][4] * dt;
                if (traffic[i][1] > 218) traffic[i][1] = -22;
                if (traffic[i][1] < -22) traffic[i][1] = 218;
            }
            GLES20.glClear(GLES20.GL_COLOR_BUFFER_BIT | GLES20.GL_DEPTH_BUFFER_BIT);
            float camX = playerX - fx * 6.2f, camY = 3.6f, camZ = playerZ - fz * 6.2f;
            Matrix.setLookAtM(view, 0, camX, camY, camZ,
                    playerX + fx * 5, 1.7f, playerZ + fz * 5, 0, 1, 0);
            Matrix.multiplyMM(mvp, 0, proj, 0, view, 0);
            drawSkyAndClouds();
            drawGeom(staticBufs, staticCounts, mvp, view);
            float[][] carColors = {col(.08f,.08f,.1f), col(.75f,.78f,.82f), col(.55f,.1f,.12f),
                    col(.1f,.25f,.55f), col(.85f,.85f,.88f), col(.2f,.2f,.22f)};
            for (int i = 0; i < traffic.length; i++) {
                Geom vg = new Geom();
                int type = (int) traffic[i][3];
                if (type == 0) carParts(vg, carColors[i % carColors.length]);
                else if (type == 1) cngParts(vg);
                else rickshawParts(vg, col(.75f, .45f, .12f));
                vg.shadow(0, 0, type == 0 ? 2.6f : 2.1f, type == 0 ? 5.4f : 3.6f, .34f);
                drawDynamic(vg, traffic[i][0], traffic[i][1], traffic[i][4] > 0 ? 0 : 180);
            }
            Geom pg = new Geom();
            playerParts(pg);
            pg.shadow(0, 0, 1.15f, 1.15f, .36f);
            drawDynamic(pg, playerX, playerZ, yaw);
        }
    }
}
