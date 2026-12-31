#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <objidl.h>
#include <gdiplus.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <commdlg.h>
#include <shellapi.h>
#include <shlobj.h>
using namespace Gdiplus;
#define API extern "C" __declspec(dllexport)
struct Shared {volatile LONG seq; DWORD window;char label[256];BYTE pixels[128*128*4];LONG attention,locked,version;RECT rect;LONG side,align,shown;volatile LONG accepts,dropBytes;WCHAR paths[32768];};
static Shared *shared;
static HMODULE mod;
static void *instance;
static HWND wnd;
static HANDLE parent;
static char folder[MAX_PATH],config[MAX_PATH],caption[256];
static Image *baseImg,*overlay;
static CRITICAL_SECTION guard;
static bool changed=true;
static int edge;
static int alignment=1;
static bool visible=true;
static RECT bounds={0,0,128,128};
static void SyncTile(){
 LONG version=shared->version;
 if(!version||(version&1))return;
 MemoryBarrier();
 RECT rect=shared->rect;
 int nextEdge=shared->side,nextAlign=shared->align;
 BOOL shown=shared->shown;
 MemoryBarrier();
 if(version!=shared->version||rect.right<=rect.left||rect.bottom<=rect.top)return;
 if(!EqualRect(&rect,&bounds)){
  bounds=rect;
  SetWindowPos(wnd,NULL,rect.left,rect.top,rect.right-rect.left,rect.bottom-rect.top,SWP_NOACTIVATE|SWP_NOZORDER);
 }
 edge=nextEdge;alignment=nextAlign;visible=shown!=0;
}
static void Publish(){
 EnterCriticalSection(&guard);
 if(changed){
  InterlockedIncrement(&shared->seq);
  lstrcpynA(shared->label,caption,256);
  ZeroMemory(shared->pixels,sizeof shared->pixels);
  Bitmap b(128,128,512,PixelFormat32bppPARGB,shared->pixels);
  {Graphics g(&b);g.SetInterpolationMode(InterpolationModeHighQualityBicubic);
   if(baseImg)g.DrawImage(baseImg,0,0,128,128);
   if(overlay)g.DrawImage(overlay,0,0,128,128);}
  changed=false;
  InterlockedIncrement(&shared->seq);
 }
 LeaveCriticalSection(&guard);
}
API void WINAPI DockletGetRootFolder(HWND h,char *p){GetCurrentDirectoryA(MAX_PATH-2,p);lstrcatA(p,"\\");}
API void WINAPI DockletGetRelativeFolder(HWND h,char *p){lstrcpynA(p,folder,MAX_PATH);}
API void WINAPI DockletSetLabel(HWND h,char *s){EnterCriticalSection(&guard);lstrcpynA(caption,s?s:"",256);changed=true;LeaveCriticalSection(&guard);}
API int WINAPI DockletGetLabel(HWND h,char *s){lstrcpynA(s,caption,256);return lstrlenA(s);}
API BOOL WINAPI DockletGetRect(HWND h,RECT *r){return GetWindowRect(h,r);}
API BOOL WINAPI DockletIsVisible(HWND h){return visible;}
API int WINAPI DockletQueryDockEdge(HWND h){return edge;}
API int WINAPI DockletQueryDockAlign(HWND h){return alignment;}
API void WINAPI DockletDoAttentionAnimation(HWND h){InterlockedIncrement(&shared->attention);}
API void WINAPI DockletLockMouseEffect(HWND h,BOOL lock){InterlockedExchange(&shared->locked,lock?1:0);}
API BOOL WINAPI DockletBrowseForImage(HWND h,char *p,char *dir){
 OPENFILENAMEA o={};o.lStructSize=sizeof o;o.hwndOwner=h;o.lpstrFile=p;o.nMaxFile=MAX_PATH;
 o.lpstrInitialDir=dir;o.lpstrFilter="Images\0*.png;*.bmp;*.ico;*.jpg\0\0";o.Flags=OFN_FILEMUSTEXIST|OFN_NOCHANGEDIR;return GetOpenFileNameA(&o);
}
API Bitmap * WINAPI DockletLoadGDIPlusImage(char *path){
 WCHAR w[1024];if(!path||!MultiByteToWideChar(CP_ACP,0,path,-1,w,1024))return NULL;
 Bitmap *b=Bitmap::FromFile(w);if(b&&b->GetLastStatus()!=Ok){delete b;return NULL;}return b;
}
static void ReplaceImage(Image **slot,Image *src,BOOL owned){
 EnterCriticalSection(&guard);
 Image *next=src&& !owned?src->Clone():src;
 if(*slot!=next)delete *slot;
 *slot=next;changed=true;LeaveCriticalSection(&guard);
}
API void WINAPI DockletSetImageFile(HWND h,char *s){ReplaceImage(&baseImg,DockletLoadGDIPlusImage(s),TRUE);}
API void WINAPI DockletSetImage(HWND h,Image *img,BOOL own){ReplaceImage(&baseImg,img,own);}
API void WINAPI DockletSetImageOverlay(HWND h,Image *img,BOOL own){ReplaceImage(&overlay,img,own);}
#define FN(name,ret,...) ((ret(WINAPI*)(__VA_ARGS__))GetProcAddress(mod,name))
static void Save(){auto fn=FN("OnSave",void,void*,char*,char*,BOOL);char group[]="Orbit";if(fn&&instance)fn(instance,config,group,FALSE);}
static BOOL MayDrop(){
 auto accept=FN("OnAcceptDropFiles",BOOL,void*);
 return instance&&accept&&GetProcAddress(mod,"OnDropFiles")&&accept(instance);
}
static void ReceiveFiles(){
 LONG length=shared->dropBytes;
 if(length<4||length>(LONG)sizeof(shared->paths)||length%2||!MayDrop()){
  InterlockedExchange(&shared->dropBytes,0);
  return;
 }
 // Deliver a private, wide-character DROPFILES list. No pointers cross the process boundary.
 HGLOBAL memory=GlobalAlloc(GHND,sizeof(DROPFILES)+length);
 if(!memory){InterlockedExchange(&shared->dropBytes,0);return;}
 DROPFILES *header=(DROPFILES*)GlobalLock(memory);
 if(!header){GlobalFree(memory);InterlockedExchange(&shared->dropBytes,0);return;}
 header->pFiles=sizeof(DROPFILES);
 header->fWide=TRUE;
 header->pt.x=(bounds.right-bounds.left)/2;
 header->pt.y=(bounds.bottom-bounds.top)/2;
 WCHAR *files=(WCHAR*)(header+1);
 CopyMemory(files,shared->paths,length);
 bool complete=files[0]&&files[length/2-1]==0&&files[length/2-2]==0;
 GlobalUnlock(memory);
 InterlockedExchange(&shared->dropBytes,0);
 auto drop=FN("OnDropFiles",void,void*,HDROP);
 if(drop&&complete)drop(instance,(HDROP)memory);
 GlobalFree(memory);
}
static LONG Capabilities(){
 LONG flags=MayDrop()?1:0;
 if(GetProcAddress(mod,"OnLeftButtonHeld"))flags|=2;
 if(GetProcAddress(mod,"OnDoubleClick"))flags|=4;
 return flags;
}
static LRESULT CALLBACK Proc(HWND h,UINT m,WPARAM w,LPARAM l){
 if(m==WM_CLOSE){PostQuitMessage(0);return 0;}
 if(!instance)return DefWindowProcA(h,m,w,l);
 if(m==WM_APP+42){SyncTile();ReceiveFiles();return 0;}
 if(m==WM_APP+41){
  if(w==1){auto f=FN("OnConfigure",BOOL,void*);if(f)f(instance);Save();}
  else{
   SyncTile();
   SIZE sz={bounds.right-bounds.left,bounds.bottom-bounds.top};
   POINT p={LOWORD(l),HIWORD(l)};
   if(!l){p.x=sz.cx/2;p.y=sz.cy/2;}
   const char *eventName=w==2?"OnDoubleClick":w==3?"OnRightButtonClick":w==4?"OnLeftButtonHeld":"OnLeftButtonClick";
   auto mouse=FN(eventName,BOOL,void*,POINT*,SIZE*);
   if(mouse)mouse(instance,&p,&sz);
  }
  return 0;
 }
 auto fn=FN("OnProcessMessage",void,void*,HWND,UINT,WPARAM,LPARAM);
 if(fn)fn(instance,h,m,w,l);
 return DefWindowProcA(h,m,w,l);
}
static void CALLBACK Tick(HWND,UINT,UINT_PTR,DWORD){
 if(WaitForSingleObject(parent,0)!=WAIT_TIMEOUT){PostQuitMessage(0);return;}
 SyncTile();Publish();
 static int poll=0;
 if(++poll%12==0)InterlockedExchange(&shared->accepts,Capabilities());
}
int main(int argc,char** argv){
 if(argc!=7)return 1;
 SetErrorMode(SEM_FAILCRITICALERRORS|SEM_NOGPFAULTERRORBOX);
 parent=OpenProcess(SYNCHRONIZE,FALSE,atoi(argv[1]));
 HANDLE map=OpenFileMappingA(FILE_MAP_WRITE,FALSE,argv[2]);
 if(!parent||!map)return 2;
 shared=(Shared*)MapViewOfFile(map,FILE_MAP_WRITE,0,0,sizeof(Shared));
 if(!shared)return 3;
 InitializeCriticalSection(&guard);
 GdiplusStartupInput input;ULONG_PTR token;
 if(GdiplusStartup(&token,&input,NULL)!=Ok)return 4;
 edge=atoi(argv[6]);
 lstrcpynA(folder,argv[3],MAX_PATH);char *end=strrchr(folder,'\\');if(!end)return 5;end[1]=0;
 lstrcpynA(config,argv[4],MAX_PATH);
 mod=LoadLibraryA(argv[3]);if(!mod)return 6;
 auto create=FN("OnCreate",void*,HWND,HINSTANCE,char*,char*);
 if(!create)return 7;
 WNDCLASSA c={};c.hInstance=GetModuleHandle(NULL);c.lpfnWndProc=Proc;c.lpszClassName="OrbitDockletHost";
 RegisterClassA(&c);
 wnd=CreateWindowA(c.lpszClassName,"",WS_POPUP,0,0,128,128,NULL,NULL,c.hInstance,NULL);
 if(!wnd)return 8;
 shared->window=(DWORD)(UINT_PTR)wnd;
 SyncTile();
 if(argv[5][0])DockletSetImageFile(wnd,argv[5]);
 char group[]="Orbit";
 BOOL restore=GetFileAttributesA(config)!=INVALID_FILE_ATTRIBUTES;
 instance=create(wnd,mod,restore?config:NULL,restore?group:NULL);
 if(!instance)return 9;
 shared->accepts=Capabilities();
 SetTimer(NULL,0,80,Tick);
 MSG msg;while(GetMessageA(&msg,NULL,0,0)>0){TranslateMessage(&msg);DispatchMessageA(&msg);}
 Save();auto destroy=FN("OnDestroy",void,void*,HWND);if(destroy)destroy(instance,wnd);
 instance=NULL;DestroyWindow(wnd);delete baseImg;delete overlay;FreeLibrary(mod);GdiplusShutdown(token);return 0;
}
