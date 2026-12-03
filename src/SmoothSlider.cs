using System;
using System.Drawing;
using System.Windows.Forms;
partial class App {
 sealed class SmoothSlider:Control {
 int value; bool drag;
 public event EventHandler Scroll;
 public int Value{get{return value;}set{int n=Math.Max(0,Math.Min(100,value));if(n==this.value)return;this.value=n;Invalidate();AccessibilityNotifyClients(AccessibleEvents.ValueChange,-1);}}
 public SmoothSlider(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;}
 void SetAt(int x){int n=(int)Math.Round((x-10)*100.0/Math.Max(1,Width-20));Value=n;if(Scroll!=null)Scroll(this,EventArgs.Empty);}
 protected override void OnPaintBackground(PaintEventArgs e){}
 protected override void OnPaint(PaintEventArgs e){PaintControlBackdrop(e.Graphics,this);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;var widget=Parent as MusicWidget;Color accent=widget==null?Purple:widget.SliderAccent;float y=Height/2f,x=10+(Width-20)*Value/100f;using(var pen=new Pen(widget!=null?widget.SliderTrack:dark?Color.FromArgb(66,57,82):Color.FromArgb(218,207,237),4)){pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;g.DrawLine(pen,10,y,Width-10,y);pen.Color=Enabled?accent:DisabledInk;if(x>10)g.DrawLine(pen,10,y,x,y);}using(var b=new SolidBrush(Enabled?(widget!=null?accent:dark?Color.FromArgb(223,202,255):Purple):DisabledInk))g.FillEllipse(b,x-6,y-6,12,12);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(Enabled&&e.Button==MouseButtons.Left){Focus();drag=true;Capture=true;SetAt(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(drag&&Enabled)SetAt(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(drag){drag=false;Capture=false;}}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)drag=false;}
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(!Enabled)return;int n=Value;if(e.KeyCode==Keys.Left)n-=5;else if(e.KeyCode==Keys.Right)n+=5;else if(e.KeyCode==Keys.Home)n=0;else if(e.KeyCode==Keys.End)n=100;else return;Value=n;if(Scroll!=null)Scroll(this,EventArgs.Empty);e.Handled=true;}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 protected override AccessibleObject CreateAccessibilityInstance(){return new SliderAccessible(this);}
 sealed class SliderAccessible:ControlAccessibleObject{readonly SmoothSlider owner;public SliderAccessible(SmoothSlider c):base(c){owner=c;}public override string Value{get{return owner.Value.ToString()+"%";}set{int n;if(owner.Enabled&&int.TryParse(value.TrimEnd('%'),out n)){owner.Value=n;if(owner.Scroll!=null)owner.Scroll(owner,EventArgs.Empty);}}}}
 }
}
