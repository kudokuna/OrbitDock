#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shellapi.h>
#define API extern "C" __declspec(dllexport)
#define HOST(name,result,...) ((result(WINAPI*)(__VA_ARGS__))GetProcAddress(GetModuleHandle(NULL),name))
static HWND tile;
API void* WINAPI OnCreate(HWND h,HINSTANCE library,char* ini,char* group){
 tile=h;
 return h;
}
API BOOL WINAPI OnAcceptDropFiles(void*){return TRUE;}
API void WINAPI OnDropFiles(void*,HDROP data){
 WCHAR first[MAX_PATH]={},last[MAX_PATH]={};
 unsigned int count=DragQueryFileW(data,0xffffffff,NULL,0);
 if(count!=2)return;
 DragQueryFileW(data,0,first,MAX_PATH);
 DragQueryFileW(data,1,last,MAX_PATH);
 if(lstrcmpW(first,L"C:\\Sample\\one picture.png")!=0||lstrcmpW(last,L"C:\\Sample\\\u0414\u0432\u0430.txt")!=0)return;
 auto label=HOST("DockletSetLabel",void,HWND,char*);
 auto get=HOST("DockletGetRect",BOOL,HWND,RECT*);
 auto edge=HOST("DockletQueryDockEdge",int,HWND);
 auto visible=HOST("DockletIsVisible",BOOL,HWND);
 auto signal=HOST("DockletDoAttentionAnimation",void,HWND);
 auto lock=HOST("DockletLockMouseEffect",void,HWND,BOOL);
 RECT box;
 if(!label||!get||!edge||!visible||!signal||!lock)return;
 if(!get(tile,&box)||box.left!=314||box.top!=246||box.right!=380||box.bottom!=312||edge(tile)!=3||!visible(tile))return;
 char text[]="Drop OK";
 label(tile,text);
 lock(tile,TRUE);
 signal(tile);
}
API BOOL WINAPI OnRightButtonClick(void*,POINT* pt,SIZE* size){
 auto label=HOST("DockletSetLabel",void,HWND,char*);
 auto lock=HOST("DockletLockMouseEffect",void,HWND,BOOL);
 if(!label||!lock||pt->x!=33||pt->y!=33||size->cx!=66||size->cy!=66)return FALSE;
 char text[]="Menu OK";
 label(tile,text);lock(tile,FALSE);return TRUE;
}

API BOOL WINAPI OnLeftButtonHeld(void*,POINT* pt,SIZE* size){
 auto label=HOST("DockletSetLabel",void,HWND,char*);
 if(!label||pt->x!=33||pt->y!=33||size->cx!=66||size->cy!=66)return FALSE;
 char text[]="Held OK";label(tile,text);return TRUE;
}
API BOOL WINAPI OnDoubleClick(void*,POINT*,SIZE*){
 auto label=HOST("DockletSetLabel",void,HWND,char*);
 if(!label)return FALSE;
 char text[]="Double OK";label(tile,text);return TRUE;
}
