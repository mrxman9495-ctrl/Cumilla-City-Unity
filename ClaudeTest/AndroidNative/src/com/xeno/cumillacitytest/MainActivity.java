package com.xeno.cumillacitytest;

// Faithful Android-native (OpenGL ES 2.0) port of the owner's Unity
// CumillaCity.cs script: same layout, colours, traffic, player, joystick, HUD.
// Unity itself is licence-blocked here, so this port is clearly NOT Unity.

import android.app.Activity;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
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
import java.util.List;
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
        hint.setText("Left side drag = move / turn");
        hint.setTextColor(0xCCFFFFFF);
        hint.setTextSize(13);
        FrameLayout.LayoutParams lp2 = new FrameLayout.LayoutParams(
                FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT);
        lp2.gravity = android.view.Gravity.BOTTOM | android.view.Gravity.CENTER_HORIZONTAL;
        lp2.setMargins(0, 0, 0, 14);
        root.addView(hint, lp2);
        setContentView(root);
    }

    static class GameView extends GLSurfaceView {
        final GameRenderer renderer = new GameRenderer();
        float stickStartX, stickStartY;
        volatile float moveX, moveY;
        boolean touching;
        GameView(android.content.Context c) {
            super(c);
            setEGLContextClientVersion(2);
            setRenderer(renderer);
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
                        moveX = dx; moveY = dy;
                    }
                    break;
                default:
                    touching = false; moveX = 0; moveY = 0; break;
            }
            return true;
        }
    }

    static class Box {
        float x, y, z, w, h, d, r, g, b;
        Box(float x, float y, float z, float w, float h, float d, float[] c) {
            this.x = x; this.y = y; this.z = z; this.w = w; this.h = h; this.d = d;
            r = c[0]; g = c[1]; b = c[2];
        }
    }

    static float[] col(float r, float g, float b) { return new float[]{r, g, b}; }

    static class GameRenderer implements GLSurfaceView.Renderer {
        int program, texProgram, gateTex;
        FloatBuffer staticBuf; int staticCount;
        final List<Box> colliders = new ArrayList<>();
        final float[][] traffic = new float[8][4]; // x,z,speed,cng
        float playerX = -3, playerZ = 0, yaw = 0;
        long lastTime;
        final float[] proj = new float[16], view = new float[16], mvp = new float[16], model = new float[16];

        List<Float> verts = new ArrayList<>();
        void quad(float[] a, float[] b, float[] c, float[] d, float[] col, float shade) {
            float[][] tri = {a, b, c, a, c, d};
            for (float[] p : tri) {
                verts.add(p[0]); verts.add(p[1]); verts.add(p[2]);
                verts.add(col[0] * shade); verts.add(col[1] * shade); verts.add(col[2] * shade);
            }
        }
        void addBox(List<Float> save, Box bx) {
            List<Float> old = verts; verts = save;
            float x0 = bx.x - bx.w / 2, x1 = bx.x + bx.w / 2;
            float y0 = bx.y - bx.h / 2, y1 = bx.y + bx.h / 2;
            float z0 = bx.z - bx.d / 2, z1 = bx.z + bx.d / 2;
            float[] c = {bx.r, bx.g, bx.b};
            quad(new float[]{x0,y1,z1}, new float[]{x1,y1,z1}, new float[]{x1,y1,z0}, new float[]{x0,y1,z0}, c, 1.0f); // top
            quad(new float[]{x0,y0,z0}, new float[]{x1,y0,z0}, new float[]{x1,y0,z1}, new float[]{x0,y0,z1}, c, 0.45f); // bottom
            quad(new float[]{x0,y0,z1}, new float[]{x1,y0,z1}, new float[]{x1,y1,z1}, new float[]{x0,y1,z1}, c, 0.85f); // +z
            quad(new float[]{x1,y0,z0}, new float[]{x0,y0,z0}, new float[]{x0,y1,z0}, new float[]{x1,y1,z0}, c, 0.65f); // -z
            quad(new float[]{x1,y0,z1}, new float[]{x1,y0,z0}, new float[]{x1,y1,z0}, new float[]{x1,y1,z1}, c, 0.75f); // +x
            quad(new float[]{x0,y0,z0}, new float[]{x0,y0,z1}, new float[]{x0,y1,z1}, new float[]{x0,y1,z0}, c, 0.55f); // -x
            verts = old;
        }
        void box(List<Float> v, float x, float y, float z, float w, float h, float d, float[] c) {
            addBox(v, new Box(x, y, z, w, h, d, c));
        }
        void sphere(List<Float> v, float cx, float cy, float cz, float sx, float sy, float sz, float[] c) {
            int lat = 8, lon = 10;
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
                    quadInto(v, pts[0], pts[1], pts[2], pts[3], c, 0.8f);
                }
            }
        }
        void quadInto(List<Float> v, float[] a, float[] b, float[] c, float[] d, float[] col, float shade) {
            List<Float> old = verts; verts = v; quad(a, b, c, d, col, shade); verts = old;
        }
        void cylinder(List<Float> v, float cx, float cy, float cz, float r, float h, float[] c) {
            int n = 12;
            for (int i = 0; i < n; i++) {
                double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n;
                quadInto(v,
                    new float[]{cx + (float)(r*Math.cos(a0)), cy - h/2, cz + (float)(r*Math.sin(a0))},
                    new float[]{cx + (float)(r*Math.cos(a1)), cy - h/2, cz + (float)(r*Math.sin(a1))},
                    new float[]{cx + (float)(r*Math.cos(a1)), cy + h/2, cz + (float)(r*Math.sin(a1))},
                    new float[]{cx + (float)(r*Math.cos(a0)), cy + h/2, cz + (float)(r*Math.sin(a0))}, c, 0.8f);
            }
        }

        void buildScene() {
            List<Float> v = new ArrayList<>();
            float[] road = col(.18f,.19f,.2f), path = col(.62f,.58f,.53f), green = col(.15f,.45f,.18f);
            float[] white = col(1,1,1), black = col(0,0,0), gray = col(.5f,.5f,.5f);
            box(v, 9, -.5f, 100, 80, 1, 240, col(.4f,.38f,.34f));
            box(v, 14, .02f, 100, 28, .05f, 240, road);
            box(v, -5, .1f, 100, 10, .2f, 240, path);
            for (int z = -20; z < 220; z += 2) {
                float[] c = ((z / 2) % 2 == 0) ? white : black;
                box(v, 0, .2f, z, .4f, .4f, 2, c);
                box(v, 14, .3f, z, .8f, .6f, 2, c);
                if (z % 8 == 0) {
                    box(v, 7, .06f, z, .2f, .02f, 3, white);
                    box(v, 21, .06f, z, .2f, .02f, 3, white);
                }
            }
            Random rnd = new Random(7);
            float[][] walls = {col(.85f,.8f,.7f), col(.7f,.4f,.3f), col(.75f,.8f,.82f)};
            float[][] shops = {col(0,.55f,.3f), col(.05f,.25f,.7f), col(.75f,.1f,.1f)};
            for (int z = -10; z < 210; z += 12) {
                for (int side : new int[]{-1, 1}) {
                    float x = side < 0 ? -15 : 34, face = x - side * 5;
                    float h = 8 + rnd.nextFloat() * 12;
                    box(v, x, h/2, z, 10, h, 11, walls[rnd.nextInt(3)]);
                    colliders.add(new Box(x, h/2, z, 10, h, 11, white));
                    for (float y = 5; y < h - 1; y += 3)
                        for (int k = -3; k <= 3; k += 3)
                            box(v, face, y, z + k, .2f, 1.6f, 1.6f, col(.2f,.3f,.4f));
                    box(v, face - side * .2f, 3.2f, z, .3f, 1.2f, 9, shops[rnd.nextInt(3)]);
                    float tx = side < 0 ? -7.5f : 29.5f;
                    box(v, tx, 2, z + 6, .6f, 4, .6f, col(.35f,.23f,.12f));
                    sphere(v, tx, 5, z + 6, 4, 3, 4, green);
                    box(v, 14, 4, z + 3, .2f, 8, .2f, gray);
                    box(v, 14, 8, z + 3, 3, .15f, .3f, gray);
                }
            }
            float[] stone = col(.75f,.74f,.7f);
            box(v, -1, 5, 60, 1.6f, 10, 1.6f, stone);
            box(v, 15, 5, 60, 1.6f, 10, 1.6f, stone);
            colliders.add(new Box(-1, 5, 60, 1.6f, 10, 1.6f, white));
            colliders.add(new Box(15, 5, 60, 1.6f, 10, 1.6f, white));
            box(v, 7, 9, 60, 17, 2.6f, 1, col(.15f,.17f,.2f));
            // Daber van o chhata
            box(v, -7, 1, 8, 2.5f, .8f, 1.5f, col(.4f,.25f,.1f));
            for (int i = 0; i < 12; i++)
                sphere(v, -7.9f + (i % 4) * .6f, 1.6f, 7.6f + (i / 4) * .4f, .5f, .5f, .5f, green);
            box(v, -7, 2.2f, 8, .1f, 2.4f, .1f, gray);
            cylinder(v, -7, 3.4f, 8, 1.5f, .08f, col(1,0,0));
            staticCount = v.size() / 6;
            staticBuf = ByteBuffer.allocateDirect(v.size() * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
            for (float f : v) staticBuf.put(f);
            staticBuf.position(0);
            for (int i = 0; i < 8; i++) {
                traffic[i][0] = (i % 4 < 2) ? 3.5f : 10.5f;
                traffic[i][1] = i * 27 + 14;
                traffic[i][2] = 6 + rnd.nextFloat() * 5;
                traffic[i][3] = (i % 2 == 1) ? 1 : 0;
            }
        }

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

        @Override public void onSurfaceCreated(GL10 gl, EGLConfig cfg) {
            GLES20.glClearColor(.55f, .75f, .95f, 1);
            GLES20.glEnable(GLES20.GL_DEPTH_TEST);
            program = makeProgram(
                "attribute vec3 aPos; attribute vec3 aCol; uniform mat4 uMVP; varying vec3 vCol;" +
                "void main(){ vCol=aCol; gl_Position=uMVP*vec4(aPos,1.0); }",
                "precision mediump float; varying vec3 vCol;" +
                "void main(){ gl_FragColor=vec4(vCol,1.0); }");
            texProgram = makeProgram(
                "attribute vec3 aPos; attribute vec2 aUv; uniform mat4 uMVP; varying vec2 vUv;" +
                "void main(){ vUv=aUv; gl_Position=uMVP*vec4(aPos,1.0); }",
                "precision mediump float; varying vec2 vUv; uniform sampler2D uTex;" +
                "void main(){ vec4 t=texture2D(uTex,vUv); if(t.a<0.1) discard; gl_FragColor=t; }");
            buildScene();
            // Gate sign texture "CUMILLA"
            Bitmap bmp = Bitmap.createBitmap(512, 128, Bitmap.Config.ARGB_8888);
            Canvas canvas = new Canvas(bmp);
            Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
            paint.setColor(Color.WHITE); paint.setTextSize(84);
            paint.setTextAlign(Paint.Align.CENTER);
            paint.setFakeBoldText(true);
            canvas.drawText("CUMILLA", 256, 92, paint);
            int[] tex = new int[1];
            GLES20.glGenTextures(1, tex, 0);
            gateTex = tex[0];
            GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, gateTex);
            GLES20.glTexParameteri(GLES20.GL_TEXTURE_2D, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR);
            GLES20.glTexParameteri(GLES20.GL_TEXTURE_2D, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR);
            GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, bmp, 0);
            bmp.recycle();
            lastTime = System.nanoTime();
        }

        @Override public void onSurfaceChanged(GL10 gl, int w, int h) {
            GLES20.glViewport(0, 0, w, h);
            Matrix.perspectiveM(proj, 0, 60, (float) w / h, 0.1f, 320);
            Matrix.scaleM(proj, 0, -1, 1, 1); // Unity left-handed: +x is screen-right
        }

        void drawBuffer(FloatBuffer buf, int count, float[] m) {
            GLES20.glUseProgram(program);
            int aPos = GLES20.glGetAttribLocation(program, "aPos");
            int aCol = GLES20.glGetAttribLocation(program, "aCol");
            int uMVP = GLES20.glGetUniformLocation(program, "uMVP");
            GLES20.glUniformMatrix4fv(uMVP, 1, false, m, 0);
            buf.position(0);
            GLES20.glEnableVertexAttribArray(aPos);
            GLES20.glVertexAttribPointer(aPos, 3, GLES20.GL_FLOAT, false, 24, buf);
            buf.position(3);
            GLES20.glEnableVertexAttribArray(aCol);
            GLES20.glVertexAttribPointer(aCol, 3, GLES20.GL_FLOAT, false, 24, buf);
            GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, count);
            GLES20.glDisableVertexAttribArray(aPos);
            GLES20.glDisableVertexAttribArray(aCol);
        }
        void drawBoxes(List<Box> boxes, float tx, float tz, float rotY) {
            List<Float> v = new ArrayList<>();
            for (Box b : boxes) addBox(v, b);
            FloatBuffer buf = ByteBuffer.allocateDirect(v.size() * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
            for (float f : v) buf.put(f);
            buf.position(0);
            Matrix.setIdentityM(model, 0);
            Matrix.translateM(model, 0, tx, 0, tz);
            Matrix.rotateM(model, 0, rotY, 0, 1, 0);
            float[] tmp = new float[16];
            Matrix.multiplyMM(tmp, 0, mvp, 0, model, 0);
            drawBuffer(buf, v.size() / 6, tmp);
        }

        GameView owner;
        @Override public void onDrawFrame(GL10 gl) {
            long now = System.nanoTime();
            float dt = Math.min(0.05f, (now - lastTime) / 1e9f);
            lastTime = now;
            float mx = 0, my = 0;
            // read joystick from the view through a static holder set below
            mx = Input.moveX; my = Input.moveY;
            yaw += mx * 110 * dt;
            double rad = Math.toRadians(yaw);
            float fx = (float) Math.sin(rad), fz = (float) Math.cos(rad);
            float nx = playerX + fx * my * 6 * dt;
            float nz = playerZ + fz * my * 6 * dt;
            boolean blocked = false;
            for (Box c : colliders) {
                if (Math.abs(nx - c.x) < c.w / 2 + .4f && Math.abs(nz - c.z) < c.d / 2 + .4f) { blocked = true; break; }
            }
            if (!blocked) { playerX = nx; playerZ = nz; }
            playerX = Math.max(-28, Math.min(42, playerX));
            playerZ = Math.max(-18, Math.min(215, playerZ));
            for (int i = 0; i < 8; i++) {
                traffic[i][1] += traffic[i][2] * dt;
                if (traffic[i][1] > 210) traffic[i][1] = -20;
            }
            GLES20.glClear(GLES20.GL_COLOR_BUFFER_BIT | GLES20.GL_DEPTH_BUFFER_BIT);
            float camX = playerX - fx * 6, camY = 0.3f + 3.2f, camZ = playerZ - fz * 6;
            Matrix.setLookAtM(view, 0, camX, camY, camZ,
                    playerX + fx * 4, 0.3f + 1.5f, playerZ + fz * 4, 0, 1, 0);
            Matrix.multiplyMM(mvp, 0, proj, 0, view, 0);
            drawBuffer(staticBuf, staticCount, mvp);
            // Gate text
            {
                float[] quad = {
                    1.5f, 10.1f, 59.4f, 0, 0,   12.5f, 10.1f, 59.4f, 1, 0,   12.5f, 7.9f, 59.4f, 1, 1,
                    1.5f, 10.1f, 59.4f, 0, 0,   12.5f, 7.9f, 59.4f, 1, 1,   1.5f, 7.9f, 59.4f, 0, 1};
                FloatBuffer buf = ByteBuffer.allocateDirect(quad.length * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
                buf.put(quad); buf.position(0);
                GLES20.glUseProgram(texProgram);
                int aPos = GLES20.glGetAttribLocation(texProgram, "aPos");
                int aUv = GLES20.glGetAttribLocation(texProgram, "aUv");
                int uMVP = GLES20.glGetUniformLocation(texProgram, "uMVP");
                GLES20.glUniformMatrix4fv(uMVP, 1, false, mvp, 0);
                GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
                GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, gateTex);
                GLES20.glUniform1i(GLES20.glGetUniformLocation(texProgram, "uTex"), 0);
                buf.position(0);
                GLES20.glEnableVertexAttribArray(aPos);
                GLES20.glVertexAttribPointer(aPos, 3, GLES20.GL_FLOAT, false, 20, buf);
                buf.position(3);
                GLES20.glEnableVertexAttribArray(aUv);
                GLES20.glVertexAttribPointer(aUv, 2, GLES20.GL_FLOAT, false, 20, buf);
                GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, 6);
                GLES20.glDisableVertexAttribArray(aPos);
                GLES20.glDisableVertexAttribArray(aUv);
            }
            // Traffic
            for (int i = 0; i < 8; i++) {
                boolean cng = traffic[i][3] == 1;
                float[] body = cng ? col(.05f,.5f,.2f) : col(.06f,.06f,.08f);
                List<Box> parts = new ArrayList<>();
                parts.add(new Box(0, .8f, 0, cng ? 1.6f : 2.2f, .8f, cng ? 2.6f : 4.4f, body));
                parts.add(new Box(0, 1.6f, -.2f, cng ? 1.5f : 1.9f, .8f, cng ? 1.8f : 2.2f,
                        cng ? body : col(.2f,.3f,.4f)));
                for (float wx : new float[]{-.9f, .9f})
                    for (float wz : new float[]{-1f, 1f})
                        parts.add(new Box(wx, .4f, wz, .3f, .8f, .8f, col(0,0,0)));
                drawBoxes(parts, traffic[i][0], traffic[i][1], 0);
            }
            // Player Yasin
            {
                List<Box> parts = new ArrayList<>();
                parts.add(new Box(0, 1.55f, 0, .8f, .9f, .4f, col(.05f,.05f,.06f)));
                parts.add(new Box(-.2f, .75f, 0, .3f, .8f, .3f, col(0,0,0)));
                parts.add(new Box(.2f, .75f, 0, .3f, .8f, .3f, col(0,0,0)));
                parts.add(new Box(0, 2.25f, 0, .45f, .45f, .45f, col(.72f,.52f,.38f)));
                drawBoxes(parts, playerX, playerZ, yaw);
            }
        }
    }

    static class Input { static volatile float moveX, moveY; }

    // wire joystick into Input
    @Override public boolean dispatchTouchEvent(MotionEvent e) {
        // handled by GameView; mirror values after super dispatch
        boolean r = super.dispatchTouchEvent(e);
        View v = ((FrameLayout) findViewById(android.R.id.content)).getChildAt(0);
        if (v instanceof FrameLayout) {
            View gv = ((FrameLayout) v).getChildAt(0);
            if (gv instanceof GameView) {
                Input.moveX = ((GameView) gv).moveX;
                Input.moveY = ((GameView) gv).moveY;
            }
        }
        return r;
    }
}
