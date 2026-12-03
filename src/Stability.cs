using System;
using System.Drawing;
using System.Windows.Forms;

partial class App {
 DialogResult Alert(string message,string title="Alice Connect",MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None){return Alert(this,message,title,buttons,icon);}
 DialogResult Alert(IWin32Window owner,string message,string title="Alice Connect",MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None){
  bool previous=dialogOpen;dialogOpen=true;
  try{using(var f=new ThemedDialog{Text=title,ClientSize=new Size(460,245),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink,Font=new Font("Segoe UI",10)}){
   var heading=StudioLabel(title,24,16,412,35);heading.Font=new Font("Segoe UI",16,FontStyle.Bold);
   var body=new TextBox{ReadOnly=true,Multiline=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,Text=message,Location=new Point(24,62),Size=new Size(412,112),BackColor=Bg,ForeColor=Ink,Font=new Font("Segoe UI",11)};
   bool two=buttons==MessageBoxButtons.YesNo||buttons==MessageBoxButtons.OKCancel;
   var yes=StudioPill(buttons==MessageBoxButtons.YesNo?T("Да","Yes"):"OK",two?238:24,188,two?198:412,39,true);yes.DialogResult=buttons==MessageBoxButtons.YesNo?DialogResult.Yes:DialogResult.OK;
   f.Controls.AddRange(new Control[]{heading,body,yes});
   if(two){var no=StudioPill(buttons==MessageBoxButtons.YesNo?T("Нет","No"):T("Отмена","Cancel"),24,188,198,39);no.DialogResult=buttons==MessageBoxButtons.YesNo?DialogResult.No:DialogResult.Cancel;f.Controls.Add(no);f.CancelButton=no;f.ActiveControl=no;}else{f.AcceptButton=yes;f.CancelButton=yes;}
   var result=owner is Control&&((Control)owner).Visible?f.ShowDialog(owner):f.ShowDialog();
   return two&&result==DialogResult.None?DialogResult.Cancel:result;
  }}finally{dialogOpen=previous;}
 }
 void ThemeAux(Form f){if(f==null||f.IsDisposed)return;f.BackColor=Bg;f.ForeColor=Ink;Chrome(f);foreach(Control c in f.Controls){var p=c as Pill;if(p!=null){p.Fill=(p==miniToggle||p==mediaPlay)?Purple:Card;p.Ink=(p==miniToggle||p==mediaPlay)?Color.White:Ink;}else if(c==mediaSource)c.ForeColor=Muted;else if(c is Label)c.ForeColor=Ink;c.Invalidate();}f.Invalidate(true);}
}
