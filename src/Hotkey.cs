using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Mini {
 const uint DefaultLockMods=1,DefaultLockKey=75; // Alt + K
 uint lockMods=DefaultLockMods,lockKey=DefaultLockKey;
 Form hotkeyDialog;

 static bool IsModifierKey(Keys k){
  return k==Keys.ShiftKey||k==Keys.LShiftKey||k==Keys.RShiftKey
   ||k==Keys.ControlKey||k==Keys.LControlKey||k==Keys.RControlKey
   ||k==Keys.Menu||k==Keys.LMenu||k==Keys.RMenu
   ||k==Keys.LWin||k==Keys.RWin||k==Keys.None;
 }

 static bool IsMouseHotkey(uint vk){
  Keys k=(Keys)vk;
  return k==Keys.MButton||k==Keys.XButton1||k==Keys.XButton2;
 }

 static bool IsAlwaysBlockedKey(Keys k){
  return IsModifierKey(k)
   ||k==Keys.Escape||k==Keys.Return||k==Keys.Enter||k==Keys.Tab||k==Keys.Space
   ||k==Keys.CapsLock||k==Keys.NumLock||k==Keys.Scroll||k==Keys.Back
   ||k==Keys.Apps||k==Keys.Sleep||k==Keys.Print||k==Keys.Packet
   ||k==Keys.LButton||k==Keys.RButton;
 }

 static bool IsGamingBlockedKey(Keys k){
  return k==Keys.W||k==Keys.A||k==Keys.S||k==Keys.D
   ||k==Keys.Q||k==Keys.E||k==Keys.R||k==Keys.T
   ||k==Keys.D1||k==Keys.D2||k==Keys.D3||k==Keys.D4||k==Keys.D5;
 }

 static bool IsAllowedHotkey(uint mods,Keys key){
  if((mods&~7u)!=0)return false; // Only Alt(1), Ctrl(2), Shift(4)
  if(IsAlwaysBlockedKey(key))return false;
  if((mods&1)!=0&&key==Keys.F4)return false; // Alt+F4
  bool hasCtrlOrAlt=(mods&3)!=0;
  if(!hasCtrlOrAlt&&IsGamingBlockedKey(key))return false;
  return true;
 }

 static string KeyLabel(Keys key){
  if(key>=Keys.D0&&key<=Keys.D9)return ((int)(key-Keys.D0)).ToString();
  if(key>=Keys.NumPad0&&key<=Keys.NumPad9)return "Num "+((int)(key-Keys.NumPad0));
  switch(key){
   case Keys.MButton:return "Mouse Orta";
   case Keys.XButton1:return "Mouse 4";
   case Keys.XButton2:return "Mouse 5";
   case Keys.Multiply:return "Num *";
   case Keys.Add:return "Num +";
   case Keys.Subtract:return "Num -";
   case Keys.Divide:return "Num /";
   case Keys.Decimal:return "Num .";
   case Keys.Prior:return "PageUp";
   case Keys.Next:return "PageDown";
   case Keys.Oemtilde:return "~";
   case Keys.OemMinus:return "-";
   case Keys.Oemplus:return "+";
   case Keys.OemOpenBrackets:return "[";
   case Keys.OemCloseBrackets:return "]";
   case Keys.OemPipe:return "\\";
   case Keys.OemSemicolon:return ";";
   case Keys.OemQuotes:return "'";
   case Keys.Oemcomma:return ",";
   case Keys.OemPeriod:return ".";
   case Keys.OemQuestion:return "/";
   default:return key.ToString();
  }
 }

 static string HotkeyText(uint mods,uint vk){
  var parts=new System.Collections.Generic.List<string>();
  if((mods&2)!=0)parts.Add("Ctrl");
  if((mods&1)!=0)parts.Add("Alt");
  if((mods&4)!=0)parts.Add("Shift");
  parts.Add(KeyLabel((Keys)vk));
  return String.Join(" + ",parts.ToArray());
 }

 static bool ParseHotkey(string text,out uint mods,out uint vk){
  mods=DefaultLockMods;vk=DefaultLockKey;
  if(String.IsNullOrWhiteSpace(text))return false;
  var p=text.Trim().Split(',');
  uint m,k;
  if(p.Length!=2||!uint.TryParse(p[0],out m)||!uint.TryParse(p[1],out k))return false;
  if(!IsAllowedHotkey(m,(Keys)k))return false;
  mods=m;vk=k;return true;
 }

 sealed class HotkeyForm:Form{
  public Func<Keys,bool> OnCapture;
  protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
   if(OnCapture!=null&&OnCapture(keyData))return true;
   return base.ProcessCmdKey(ref msg,keyData);
  }
 }

 sealed class MouseCaptureFilter:IMessageFilter{
  readonly Form owner;
  readonly Action<Keys> onButton;
  public MouseCaptureFilter(Form f,Action<Keys> cb){owner=f;onButton=cb;}
  public bool PreFilterMessage(ref Message m){
   if(owner.IsDisposed||!owner.Visible)return false;
   if(m.Msg!=0x0207&&m.Msg!=0x020B&&m.Msg!=0x020C)return false;
   var ctrl=Control.FromHandle(m.HWnd);
   if(ctrl==null||ctrl.FindForm()!=owner)return false;
   if(m.Msg==0x020C)return true;
   if(m.Msg==0x0207){onButton(Keys.MButton);return true;}
   int xb=(int)((m.WParam.ToInt64()>>16)&0xFFFF);
   if(xb==1){onButton(Keys.XButton1);return true;}
   if(xb==2){onButton(Keys.XButton2);return true;}
   return false;
  }
 }

 void ShowHotkeyPicker(){
  if(game||IsDisposed)return;
  if(hotkeyDialog!=null&&!hotkeyDialog.IsDisposed){hotkeyDialog.Activate();return;}
  if(registered){UnregisterHotKey(Handle,73);registered=false;}
  uint pendingMods=lockMods,pendingKey=lockKey;
  var f=new HotkeyForm{
   Text=(SpotifyApp?"Spotify Overlay":"YouTube Music Overlay")+" • Oyun kilidi kısayolu",
   Icon=Icon,ClientSize=new Size(424,254),FormBorderStyle=FormBorderStyle.FixedDialog,
   MinimizeBox=false,MaximizeBox=false,StartPosition=FormStartPosition.Manual,
   ShowInTaskbar=false,TopMost=TopMost,BackColor=A(255,0x19162a),KeyPreview=true,
   AutoScaleMode=AutoScaleMode.None
  };
  hotkeyDialog=f;
  var normal=new Font("Segoe UI",13,GraphicsUnit.Pixel);
  var bold=new Font("Segoe UI Semibold",14,GraphicsUnit.Pixel);
  var big=new Font("Segoe UI Semibold",24,GraphicsUnit.Pixel);
  Color soft=A(255,0xe3ddf6),warn=A(255,0xffb3c1),okCol=A(255,0x9affea);

  var titleLbl=new Label{Text="Yeni oyun kilidi kısayoluna bas",Bounds=new Rectangle(22,16,380,26),Font=bold,ForeColor=Color.White,BackColor=Color.Transparent,UseMnemonic=false};
  var box=new Label{Text=HotkeyText(pendingMods,pendingKey),Bounds=new Rectangle(22,50,380,58),Font=big,ForeColor=Color.White,BackColor=A(255,0x332454),TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false};
  var hint=new Label{Text="Tek başına WASD, Q/E/R/T, 1–5, Space, Tab, Shift, Enter kullanılamaz.\r\nNumpad, F1–F24, Mouse 4/5/Orta veya Ctrl/Alt kombinasyonu atayabilirsin.",Bounds=new Rectangle(22,118,380,42),Font=normal,ForeColor=soft,BackColor=Color.Transparent,UseMnemonic=false};
  var feedback=new Label{Text="İstediğin tuşa bas, ardından Kaydet’e tıkla.",Bounds=new Rectangle(22,166,380,26),Font=normal,ForeColor=okCol,BackColor=Color.Transparent,UseMnemonic=false};

  Func<string,int,int,Button> mkBtn=(txt,x,w)=>{
   var b=new Button{Text=txt,Bounds=new Rectangle(x,204,w,34),FlatStyle=FlatStyle.Flat,BackColor=A(255,0x624196),ForeColor=Color.White,Font=bold,TabStop=false};
   b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=A(255,0x7856b6);
   f.Controls.Add(b);return b;
  };
  var resetBtn=mkBtn("Varsayılan (Alt + K)",22,158);
  var saveBtn=mkBtn("Kaydet",192,102);
  var cancelBtn=mkBtn("İptal",306,96);
  resetBtn.BackColor=A(255,0x3c2d5c);cancelBtn.BackColor=A(255,0x3c2d5c);

  f.Controls.AddRange(new Control[]{titleLbl,box,hint,feedback});
  f.OnCapture=keyData=>{
   Keys k=keyData&Keys.KeyCode;
   Keys modsFlags=keyData&Keys.Modifiers;
   if(k==Keys.Escape&&modsFlags==Keys.None){f.Close();return true;}
   if(IsModifierKey(k))return true;
   uint m=0;
   if((modsFlags&Keys.Alt)!=0)m|=1;
   if((modsFlags&Keys.Control)!=0)m|=2;
   if((modsFlags&Keys.Shift)!=0)m|=4;
   if(!IsAllowedHotkey(m,k)){
    feedback.ForeColor=warn;
    feedback.Text=HotkeyText(m,(uint)k)+" atanamaz. Ctrl/Alt ekle veya başka bir tuş seç.";
    return true;
   }
   pendingMods=m;pendingKey=(uint)k;
   box.Text=HotkeyText(pendingMods,pendingKey);
   feedback.ForeColor=okCol;
   feedback.Text="Seçildi: "+box.Text+" — uygulamak için Kaydet’e bas.";
   return true;
  };

  resetBtn.Click+=(o,e)=>{
   pendingMods=DefaultLockMods;pendingKey=DefaultLockKey;
   box.Text=HotkeyText(pendingMods,pendingKey);
   feedback.ForeColor=okCol;
   feedback.Text="Varsayılan kısayol seçildi (Alt + K).";
  };
  saveBtn.Click+=(o,e)=>{
   lockMods=pendingMods;lockKey=pendingKey;
   ApplyPrefs();
   f.Close();
   if(!registered){
    MessageBox.Show(this,HotkeyText(lockMods,lockKey)+" başka bir uygulama tarafından kullanılıyor. Farklı bir kısayol seçebilirsin.",
     "Kısayol kullanımda",MessageBoxButtons.OK,MessageBoxIcon.Warning);
   }
  };
  cancelBtn.Click+=(o,e)=>f.Close();

  bool prevM=GetAsyncKeyState(4)<0,prevX1=GetAsyncKeyState(5)<0,prevX2=GetAsyncKeyState(6)<0;
  Action<Keys> captureMouse=mk=>{
   if(Down(91)||Down(92))return;
   uint m=(Down(18)?1u:0u)|(Down(17)?2u:0u)|(Down(16)?4u:0u);
   if(!IsAllowedHotkey(m,mk))return;
   if(mk==Keys.MButton)prevM=true;else if(mk==Keys.XButton1)prevX1=true;else if(mk==Keys.XButton2)prevX2=true;
   pendingMods=m;pendingKey=(uint)mk;
   box.Text=HotkeyText(pendingMods,pendingKey);
   feedback.ForeColor=okCol;
   feedback.Text="Seçildi: "+box.Text+" — uygulamak için Kaydet’e bas.";
  };
  var mouseFilter=new MouseCaptureFilter(f,captureMouse);
  Application.AddMessageFilter(mouseFilter);
  var mousePoll=new Timer{Interval=32};
  mousePoll.Tick+=(o,e)=>{
   if(f.IsDisposed||!f.Visible||GetForegroundWindow()!=f.Handle){prevM=Down(4);prevX1=Down(5);prevX2=Down(6);return;}
   short sm=GetAsyncKeyState(4),sx1=GetAsyncKeyState(5),sx2=GetAsyncKeyState(6);
   bool dm=sm<0,dx1=sx1<0,dx2=sx2<0;
   if((dm&&!prevM)||(!prevM&&(sm&1)!=0))captureMouse(Keys.MButton);
   else if((dx1&&!prevX1)||(!prevX1&&(sx1&1)!=0))captureMouse(Keys.XButton1);
   else if((dx2&&!prevX2)||(!prevX2&&(sx2&1)!=0))captureMouse(Keys.XButton2);
   prevM=dm;prevX1=dx1;prevX2=dx2;
  };
  mousePoll.Start();

  f.FormClosed+=(o,e)=>{
   mousePoll.Stop();mousePoll.Dispose();
   Application.RemoveMessageFilter(mouseFilter);
   hotkeyDialog=null;normal.Dispose();bold.Dispose();big.Dispose();
   if(!IsDisposed&&keysReady)BindKeys();
  };
  var area=Screen.FromControl(this).WorkingArea;
  var pos=FitPanel(area,Bounds,f.Width,f.Height);
  f.Location=new Point(Math.Max(area.Left,Math.Min(pos.X,area.Right-f.Width)),Math.Max(area.Top,Math.Min(pos.Y,area.Bottom-f.Height)));
  f.Show(this);
 }
}
