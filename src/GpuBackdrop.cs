using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// GPU shader renderer for the background only. No effect on media, Bluetooth or input handling.
// Every context is owned by the UI thread; the original software renderer is always available.
internal sealed class GpuBackdrop : IDisposable {
 const int CW=512,CH=256;
 const uint GL_VERTEX_SHADER=0x8B31,GL_FRAGMENT_SHADER=0x8B30,GL_COMPILE_STATUS=0x8B81,GL_LINK_STATUS=0x8B82;
 const uint GL_FRAMEBUFFER=0x8D40,GL_COLOR_ATTACHMENT0=0x8CE0,GL_FRAMEBUFFER_COMPLETE=0x8CD5,GL_TEXTURE_2D=0x0DE1,GL_RGBA=0x1908,GL_RGBA8=0x8058,GL_BGRA=0x80E1,GL_UNSIGNED_BYTE=0x1401;
 [StructLayout(LayoutKind.Sequential)] struct PFD {
  public ushort Size,Version;public uint Flags;public byte PixelType,ColorBits,RedBits,RedShift,GreenBits,GreenShift,BlueBits,BlueShift,AlphaBits,AlphaShift,AccumBits,AccumRedBits,AccumGreenBits,AccumBlueBits,AccumAlphaBits,DepthBits,StencilBits,AuxBuffers,LayerType,Reserved;
  public uint LayerMask,VisibleMask,DamageMask;
 }
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr hwnd);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr hwnd,IntPtr hdc);
 [DllImport("gdi32.dll")]static extern int ChoosePixelFormat(IntPtr hdc,ref PFD pfd);
 [DllImport("gdi32.dll")]static extern bool SetPixelFormat(IntPtr hdc,int n,ref PFD pfd);
 [DllImport("opengl32.dll")]static extern IntPtr wglCreateContext(IntPtr dc);
 [DllImport("opengl32.dll")]static extern bool wglMakeCurrent(IntPtr dc,IntPtr context);
 [DllImport("opengl32.dll")]static extern bool wglDeleteContext(IntPtr context);
 [DllImport("opengl32.dll",CharSet=CharSet.Ansi)]static extern IntPtr wglGetProcAddress(string name);
 [DllImport("opengl32.dll")]static extern IntPtr glGetString(uint name);
 [DllImport("opengl32.dll")]static extern uint glGetError();
 [DllImport("opengl32.dll")]static extern void glViewport(int x,int y,int w,int h);
 [DllImport("opengl32.dll")]static extern void glBegin(uint mode);
 [DllImport("opengl32.dll")]static extern void glEnd();
 [DllImport("opengl32.dll")]static extern void glVertex2f(float x,float y);
 [DllImport("opengl32.dll")]static extern void glGenTextures(int count,out uint texture);
 [DllImport("opengl32.dll")]static extern void glDeleteTextures(int count,ref uint texture);
 [DllImport("opengl32.dll")]static extern void glBindTexture(uint target,uint texture);
 [DllImport("opengl32.dll")]static extern void glTexParameteri(uint target,uint name,int value);
 [DllImport("opengl32.dll")]static extern void glTexImage2D(uint target,int level,int format,int w,int h,int border,uint sourceFormat,uint sourceType,IntPtr data);
 [DllImport("opengl32.dll")]static extern void glReadBuffer(uint buffer);
 [DllImport("opengl32.dll")]static extern void glPixelStorei(uint pname,int value);
 [DllImport("opengl32.dll")]static extern void glReadPixels(int x,int y,int w,int h,uint format,uint type,[Out] byte[] bytes);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate uint CreateShader(uint kind);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void ShaderSource(uint shader,int count,IntPtr strings,IntPtr lengths);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void ShaderOp(uint shader);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void GetParam(uint shader,uint name,out int value);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate uint CreateProgram();
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void Attach(uint program,uint shader);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate int Location(uint program,[MarshalAs(UnmanagedType.LPStr)]string name);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void UniformI(int loc,int value);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void UniformF(int loc,float value);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void Uniform2(int loc,float x,float y);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void Uniform3(int loc,float x,float y,float z);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void UniformArray(int loc,int count,[In]float[] data);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void Gen(int n,out uint id);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void Delete(int n,ref uint id);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void Bind(uint target,uint id);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate void AttachTexture(uint target,uint attachment,uint texTarget,uint texture,int level);
 [UnmanagedFunctionPointer(CallingConvention.Winapi)]delegate uint Check(uint target);
 readonly System.Collections.Generic.Dictionary<string,int> locations=new System.Collections.Generic.Dictionary<string,int>();
 NativeWindow window;IntPtr dc,ctx;uint program,texture,fbo;bool disposed;Bitmap bitmap;byte[] pixels;
 ShaderOp useProgram,deleteProgram,deleteShader;UniformI ui;UniformF uf;Uniform2 u2;Uniform3 u3;UniformArray ua;Bind bindFbo;Delete deleteFbo;
 public string Renderer{get;private set;}
 public double LastMs{get;private set;}
 public GpuBackdrop(){
  try{
   window=new NativeWindow();window.CreateHandle(new CreateParams{Caption="Alice GPU renderer",Style=unchecked((int)0x80000000),ClassStyle=0x20,Width=CW,Height=CH});
   dc=GetDC(window.Handle);if(dc==IntPtr.Zero)throw new InvalidOperationException("GPU DC unavailable");
   var pf=new PFD{Size=(ushort)Marshal.SizeOf(typeof(PFD)),Version=1,Flags=0x04|0x20|0x01,PixelType=0,ColorBits=32,AlphaBits=8};
   int fmt=ChoosePixelFormat(dc,ref pf);if(fmt==0||!SetPixelFormat(dc,fmt,ref pf))throw new InvalidOperationException("OpenGL pixel format unavailable");
   ctx=wglCreateContext(dc);if(ctx==IntPtr.Zero||!wglMakeCurrent(dc,ctx))throw new InvalidOperationException("OpenGL context unavailable");
   Renderer=Marshal.PtrToStringAnsi(glGetString(0x1F01))??"Unknown";
   if(Renderer.IndexOf("GDI Generic",StringComparison.OrdinalIgnoreCase)>=0||Renderer.IndexOf("Software",StringComparison.OrdinalIgnoreCase)>=0)throw new InvalidOperationException("Hardware renderer unavailable: "+Renderer);
   var create=Load<CreateShader>("glCreateShader");var src=Load<ShaderSource>("glShaderSource");var compile=Load<ShaderOp>("glCompileShader");var get=Load<GetParam>("glGetShaderiv");
   deleteShader=Load<ShaderOp>("glDeleteShader");deleteProgram=Load<ShaderOp>("glDeleteProgram");
   uint vs=0,fs=0;
   try{
    vs=Compile(create,src,compile,get,GL_VERTEX_SHADER,Vertex);fs=Compile(create,src,compile,get,GL_FRAGMENT_SHADER,Fragment);
    program=Load<CreateProgram>("glCreateProgram")();var attach=Load<Attach>("glAttachShader");attach(program,vs);attach(program,fs);Load<ShaderOp>("glLinkProgram")(program);
    int ok;Load<GetParam>("glGetProgramiv")(program,GL_LINK_STATUS,out ok);if(ok==0)throw new InvalidOperationException("GPU program link failed");
   }finally{if(vs!=0)deleteShader(vs);if(fs!=0)deleteShader(fs);}
   useProgram=Load<ShaderOp>("glUseProgram");ui=Load<UniformI>("glUniform1i");uf=Load<UniformF>("glUniform1f");u2=Load<Uniform2>("glUniform2f");u3=Load<Uniform3>("glUniform3f");ua=Load<UniformArray>("glUniform1fv");
   var loc=Load<Location>("glGetUniformLocation");foreach(string name in new[]{"resolution","topColor","bottomColor","accentColor","secondaryColor","lightMode","mode","level","hit","phase","intensity","beatAge","bands[0]"})locations[name]=loc(program,name);
   bindFbo=Load<Bind>("glBindFramebuffer","glBindFramebufferEXT");deleteFbo=Load<Delete>("glDeleteFramebuffers","glDeleteFramebuffersEXT");
   Load<Gen>("glGenFramebuffers","glGenFramebuffersEXT")(1,out fbo);
   glGenTextures(1,out texture);glBindTexture(GL_TEXTURE_2D,texture);
   glTexParameteri(GL_TEXTURE_2D,0x2801,0x2601);glTexParameteri(GL_TEXTURE_2D,0x2800,0x2601);glTexImage2D(GL_TEXTURE_2D,0,(int)GL_RGBA8,CW,CH,0,GL_RGBA,GL_UNSIGNED_BYTE,IntPtr.Zero);
   bindFbo(GL_FRAMEBUFFER,fbo);Load<AttachTexture>("glFramebufferTexture2D","glFramebufferTexture2DEXT")(GL_FRAMEBUFFER,GL_COLOR_ATTACHMENT0,GL_TEXTURE_2D,texture,0);
   if(Load<Check>("glCheckFramebufferStatus","glCheckFramebufferStatusEXT")(GL_FRAMEBUFFER)!=GL_FRAMEBUFFER_COMPLETE)throw new InvalidOperationException("GPU framebuffer incomplete");
   bindFbo(GL_FRAMEBUFFER,0);wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);
  }catch{Dispose();throw;}
 }
 static T Load<T>(params string[] names) where T:class{
  foreach(string n in names){IntPtr p=wglGetProcAddress(n);long x=p.ToInt64();if(x!=0&&x!=1&&x!=2&&x!=3&&x!=-1)return Marshal.GetDelegateForFunctionPointer(p,typeof(T)) as T;}
  throw new NotSupportedException(names[0]);
 }
 uint Compile(CreateShader create,ShaderSource source,ShaderOp compile,GetParam get,uint kind,string code){
  uint s=create(kind);IntPtr str=Marshal.StringToHGlobalAnsi(code),array=Marshal.AllocHGlobal(IntPtr.Size);
  try{Marshal.WriteIntPtr(array,str);source(s,1,array,IntPtr.Zero);compile(s);int ok;get(s,GL_COMPILE_STATUS,out ok);if(ok==0){deleteShader(s);throw new InvalidOperationException("GPU shader compilation failed");}return s;}
  finally{Marshal.FreeHGlobal(str);Marshal.FreeHGlobal(array);}
 }
 int L(string n){return locations[n];}
 void SetColor(string n,Color c){u3(L(n),c.R/255f,c.G/255f,c.B/255f);}
 public void Paint(Graphics g,Size size,Color top,Color bottom,Color accent,Color secondary,bool light,int mode,float level,float hit,float[] bands,double phase,int intensity,float beatAge){
  if(disposed)throw new ObjectDisposedException("GPU renderer");
  int w=Math.Max(1,Math.Min(CW,size.Width)),h=Math.Max(1,Math.Min(CH,size.Height));
  if(!wglMakeCurrent(dc,ctx))throw new InvalidOperationException("GPU context lost");
  var sw=System.Diagnostics.Stopwatch.StartNew();
  try{
   bindFbo(GL_FRAMEBUFFER,fbo);glViewport(0,0,w,h);useProgram(program);
   u2(L("resolution"),w,h);SetColor("topColor",top);SetColor("bottomColor",bottom);SetColor("accentColor",accent);SetColor("secondaryColor",secondary);
   ui(L("lightMode"),light?1:0);ui(L("mode"),mode);uf(L("level"),level);uf(L("hit"),hit);uf(L("phase"),(float)(phase%628.3185307));uf(L("intensity"),intensity/100f);uf(L("beatAge"),beatAge);ua(L("bands[0]"),24,bands??new float[24]);
   glBegin(0x0007);glVertex2f(-1,-1);glVertex2f(1,-1);glVertex2f(1,1);glVertex2f(-1,1);glEnd();
   if(pixels==null||pixels.Length<w*h*4)pixels=new byte[w*h*4];
   glReadBuffer(GL_COLOR_ATTACHMENT0);glPixelStorei(0x0D05,4);glReadPixels(0,0,w,h,GL_BGRA,GL_UNSIGNED_BYTE,pixels);
   if(glGetError()!=0)throw new InvalidOperationException("GPU render error");
   if(bitmap==null||bitmap.Width!=w||bitmap.Height!=h){if(bitmap!=null)bitmap.Dispose();bitmap=new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
   var d=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
   try{for(int y=0;y<h;y++)Marshal.Copy(pixels,(h-1-y)*w*4,IntPtr.Add(d.Scan0,y*d.Stride),w*4);}finally{bitmap.UnlockBits(d);}
   var state=g.Save();try{g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(bitmap,new Rectangle(Point.Empty,size));}finally{g.Restore(state);}
  }finally{useProgram(0);bindFbo(GL_FRAMEBUFFER,0);wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);LastMs=sw.Elapsed.TotalMilliseconds;}
 }
 public void Dispose(){
  if(disposed)return;disposed=true;
  if(bitmap!=null){bitmap.Dispose();bitmap=null;}
  if(ctx!=IntPtr.Zero){
   if(wglMakeCurrent(dc,ctx)){try{if(program!=0&&deleteProgram!=null)deleteProgram(program);if(fbo!=0&&deleteFbo!=null)deleteFbo(1,ref fbo);if(texture!=0)glDeleteTextures(1,ref texture);}catch{}wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);}
   wglDeleteContext(ctx);ctx=IntPtr.Zero;
  }
  if(dc!=IntPtr.Zero&&window!=null){ReleaseDC(window.Handle,dc);dc=IntPtr.Zero;}if(window!=null){window.DestroyHandle();window=null;}
 }
 const string Vertex="#version 120\nvoid main(){gl_Position=gl_Vertex;}";
 const string Fragment=@"#version 120
uniform vec2 resolution;
uniform vec3 topColor,bottomColor,accentColor,secondaryColor;
uniform int lightMode,mode;
uniform float level,hit,phase,intensity,beatAge,bands[24];
float bell(float x){return exp(-x*x);}
float blob(vec2 uv,vec2 c,vec2 s){vec2 q=(uv-c)/s;return exp(-dot(q,q));}
float bandAt(float u){float f=clamp(u,0.0,1.0)*22.0;int i=int(f);return mix(bands[i],bands[i+1],fract(f));}
void main(){
 vec2 uv=gl_FragCoord.xy/resolution;uv.y=1.0-uv.y;
 float u=uv.x,v=uv.y,p=phase;
 float bass=(bands[0]+bands[1]+bands[2]+bands[3])*.25;
 float mid=(bands[8]+bands[10]+bands[12])*.333;
 float high=(bands[16]+bands[20]+bands[23])*.333;
 float amp=clamp(level*1.45+hit*.38,0.,1.)*intensity;
 float a=0.,b=0.,c=0.;
 if(mode==2){
  float f=bandAt(u);
  float y1=.25+sin(u*4.4+p*.40)*(.18+bass*.18)+f*.075;
  float y2=.70+sin(u*4.8-p*.30+1.9)*(.15+mid*.14)-f*.065;
  float y3=.48+sin(u*3.1+p*.22+3.1)*.24;
  a=bell((v-y1)/(.11+bass*.14+hit*.055))*(.45+.55*bell((u-.65)/.66));
  b=bell((v-y2)/(.13+mid*.12))*.78;
  c=bell((v-y3)/(.045+high*.06))*hit*.55;
 }else if(mode==3){
  float rad=length((uv-vec2(.72,.46))*vec2(1.6,1.));
  float age=clamp(beatAge,0.,3.);
  a=bell((rad-(.08+age*1.12))/(.035+age*.04))*clamp(1.-age*1.1,0.,1.)*(.4+hit*.6);
  b=bell(rad/(.50+bass*.18))*(.22+hit*.78);c=bell(rad/.24)*hit*.48;
 }else if(mode==5){
  a=blob(uv,vec2(.29+sin(p*.36)*.16,.29+cos(p*.30)*.18),vec2(.4+bass*.21+hit*.08,.43+bass*.19));
  b=blob(uv,vec2(.76+cos(p*.26)*.15,.72+sin(p*.31)*.2),vec2(.45+mid*.18,.64));
  c=blob(uv,vec2(.62+sin(p*.23+1.7)*.19,.16+cos(p*.35+2.1)*.17),vec2(.27+high*.12,.33))*.65;
 }else if(mode==6||mode==7){
  a=blob(uv,vec2(.62+sin(p*.23+1.7)*.19,.16+cos(p*.35+2.1)*.17),vec2(.68+bass*.12,.69));
  b=blob(uv,vec2(.29+sin(p*.36)*.16,.90),vec2(.64,.53))*.65;
  c=blob(uv,vec2(.79,.34),vec2(.45,.53))*hit*.55;
 }else if(mode==8){
  float center=.5+sin(u*6.28-p*.37)*(.17+bass*.15);
  a=bell((v-center)/(.10+mid*.12));
  b=bell((v-center-.20)/(.07+high*.10))*.75;
  c=bell((v-center+.09)/.035)*hit*.6;
 }else if(mode==9){
  a=blob(uv,vec2(.48,.52),vec2(.22+bass*.50+hit*.16,.28+bass*.60));
  b=blob(uv,vec2(.83,.2),vec2(.38,.45))*.6;
  c=blob(uv,vec2(.48,.52),vec2(.14+hit*.22,.19+hit*.22))*hit;
 }else if(mode==10){
  vec2 q=(uv-vec2(.68,.5))*vec2(1.45,1.);float rad=length(q),angle=atan(q.y,q.x);
  float orbit=.33+sin(angle*3.+p*.22)*(.03+mid*.07);
  a=bell((rad-orbit)/(.035+bass*.05));b=bell((rad-orbit-.16)/.06)*.7;
  c=bell((rad-orbit+.08)/.026)*hit;
 }else if(mode==11){
  a=blob(uv,vec2(.86,.95),vec2(.38+bass*.12,.27+hit*.16))*.38;
 }else{
  a=blob(uv,vec2(.76,.69),vec2(.70,.72))*.65;b=blob(uv,vec2(.15,.24),vec2(.48,.55))*.4;
 }
 float gain=amp*(lightMode==1?.37:.64);
 vec3 color=mix(topColor,bottomColor,clamp(.20*u+.80*v,0.,1.));
 color=mix(color,accentColor,clamp(a*gain,0.,1.));
 color=mix(color,secondaryColor,clamp(b*gain*.75,0.,1.));
 vec3 rim=lightMode==1?vec3(1.):mix(accentColor,vec3(1.),.45);
 color=mix(color,rim,clamp(c*gain*.72,0.,1.));
 if(lightMode==0)color*=1.-.10*v-.07*(1.-u)*(1.-v);
 gl_FragColor=vec4(clamp(color,0.,1.),1.);
}";
}
