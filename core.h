#pragma once
#define _WIN32_WINNT 0x0A00
#define WINVER 0x0A00
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <wchar.h>
#include <math.h>
#include <bcrypt.h>
#include <commdlg.h>
#include <shellapi.h>
#include <windowsx.h>
#define MAX_EVENTS 1000000u
#define MAX_BYTES (64u*1024*1024)
#define MAX_PATHLEN 32768
#pragma pack(push,1)
struct Ev { double t; uint8_t k; int32_t a,b,c; };
#pragma pack(pop)
static_assert(sizeof(Ev)==21,"format");
struct Clip { Ev* e; unsigned n,cap,w,h; WCHAR name[120]; };
struct Buf { unsigned char* p; size_t n,cap; };
static void* alloc(size_t n){return HeapAlloc(GetProcessHeap(),0,n);}
static void* renew(void* p,size_t n){return p?HeapReAlloc(GetProcessHeap(),0,p,n):alloc(n);}
static void release(void* p){if(p)HeapFree(GetProcessHeap(),0,p);}
static void freeclip(Clip &c){release(c.e);c={};}
static void freebuf(Buf &b){release(b.p);b={};}
static bool append(Buf &b,const void* data,size_t n){if(n>MAX_BYTES-b.n)return false;if(b.n+n>b.cap){size_t z=b.cap?b.cap*2:4096;if(z<b.n+n)z=b.n+n;if(z>MAX_BYTES)z=MAX_BYTES;void* p=renew(b.p,z);if(!p)return false;b.p=(unsigned char*)p;b.cap=z;}memcpy(b.p+b.n,data,n);b.n+=n;return true;}
template<class T> static bool put(Buf&b,T v){return append(b,&v,sizeof(v));}
static bool push(Clip&c,Ev e){if(c.n>=MAX_EVENTS)return false;if(c.n==c.cap){unsigned z=c.cap?c.cap*2:1024;if(z>MAX_EVENTS)z=MAX_EVENTS;void* p=renew(c.e,z*sizeof(Ev));if(!p)return false;c.e=(Ev*)p;c.cap=z;}c.e[c.n++]=e;return true;}
static bool valid(const Clip&c){if(!c.n||c.n>MAX_EVENTS||!c.w||c.w>65535||!c.h||c.h>65535)return false;double t=0;for(unsigned i=0;i<c.n;i++){const Ev&e=c.e[i];if(!(e.t>=t&&e.t<=86400))return false;t=e.t;if(e.k==4){if(e.a<1||e.a>254||e.b<0||e.b>1||e.c<0||e.c>1)return false;}else if(e.a< -200000||e.a>200000||e.b< -200000||e.b>200000||!((e.k==0&&e.c==0)||(e.k==1&&((e.c>=0&&e.c<=4)||(e.c>=16&&e.c<=20)))||((e.k==2||e.k==3)&&e.c&&e.c>=-32768&&e.c<=32767)))return false;}return true;}
static void initclip(Clip&c){c.w=GetSystemMetrics(SM_CXSCREEN);c.h=GetSystemMetrics(SM_CYSCREEN);lstrcpyW(c.name,L"Recording");}
static bool fileRead(const WCHAR*path,Buf&b){HANDLE f=CreateFileW(path,GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_DELETE,0,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,0);if(f==INVALID_HANDLE_VALUE)return false;LARGE_INTEGER s;DWORD n=0;bool ok=GetFileSizeEx(f,&s)&&s.QuadPart>0&&s.QuadPart<=MAX_BYTES; if(ok){b.p=(unsigned char*)alloc((size_t)s.QuadPart+1);ok=b.p&&ReadFile(f,b.p,(DWORD)s.QuadPart,&n,0)&&n==s.QuadPart;if(ok){b.n=b.cap=n;b.p[n]=0;}}CloseHandle(f);if(!ok)freebuf(b);return ok;}
static bool fileWrite(const WCHAR*path,const void*p,size_t n){WCHAR tmp[MAX_PATHLEN];if(lstrlenW(path)>MAX_PATHLEN-50)return false;swprintf(tmp,MAX_PATHLEN,L"%ls.replayarc-%lu-%llu.tmp",path,GetCurrentProcessId(),GetTickCount64());HANDLE f=CreateFileW(tmp,GENERIC_WRITE,0,0,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,0);if(f==INVALID_HANDLE_VALUE)return false;DWORD w=0;bool ok=WriteFile(f,p,(DWORD)n,&w,0)&&w==n&&FlushFileBuffers(f);CloseHandle(f);if(ok)ok=MoveFileExW(tmp,path,MOVEFILE_REPLACE_EXISTING|MOVEFILE_WRITE_THROUGH);if(!ok)DeleteFileW(tmp);return ok;}
static bool sha(const void*p,size_t n,unsigned char*out){BCRYPT_ALG_HANDLE a=0;BCRYPT_HASH_HANDLE h=0;DWORD sz=0,w=0;unsigned char*obj=0;bool ok=false;if(BCryptOpenAlgorithmProvider(&a,BCRYPT_SHA256_ALGORITHM,0,0)>=0&&BCryptGetProperty(a,BCRYPT_OBJECT_LENGTH,(PUCHAR)&sz,sizeof(sz),&w,0)>=0&&(obj=(unsigned char*)alloc(sz))&&BCryptCreateHash(a,&h,obj,sz,0,0,0)>=0&&BCryptHashData(h,(PUCHAR)p,(ULONG)n,0)>=0&&BCryptFinishHash(h,out,32,0)>=0)ok=true;if(h)BCryptDestroyHash(h);if(a)BCryptCloseAlgorithmProvider(a,0);release(obj);return ok;}
template<class T> static T readnum(const unsigned char*p){T x;memcpy(&x,p,sizeof x);return x;}
static bool extkey(int x){switch(x){case 0x21:case 0x22:case 0x23:case 0x24:case 0x25:case 0x26:case 0x27:case 0x28:case 0x2c:case 0x2d:case 0x2e:case 0x5b:case 0x5c:case 0x5d:case 0x6f:case 0x90:case 0xa3:case 0xa5:return true;default:return false;}}
bool loadclip(const WCHAR*path,Clip&c);
bool saveclip(const WCHAR*path,const Clip&c,bool json=false,bool forceFallback=false,bool compact=true);
static bool playKeyValid(int k){return (k>=VK_F1&&k<=VK_F24)||k==VK_PAUSE||k==VK_SCROLL;}
static bool recordKeyValid(int k){return k>=8&&k<=254&&k!=VK_PACKET&&k!=VK_PROCESSKEY&&k!=VK_LWIN&&k!=VK_RWIN&&k!=VK_SHIFT&&k!=VK_CONTROL&&k!=VK_MENU&&!(k>=VK_LSHIFT&&k<=VK_RMENU)&&MapVirtualKeyW(k,MAPVK_VK_TO_VSC)!=0;}
struct Playlist { Clip* tracks[5];unsigned n;double speed;unsigned repeats;bool scale;int stop; };
static bool checkplay(const Playlist&p){if(!p.n||p.n>5||!(p.speed>=.1&&p.speed<=100)||p.repeats>1000)return false;for(unsigned i=0;i<p.n;i++)if(!valid(*p.tracks[i]))return false;return true;}
struct Sink { bool (*dispatch)(void*,const Ev&);void* ctx; };
struct Result { uint64_t dispatched;bool cancelled,failed; };
extern LARGE_INTEGER freq;
static double clocksec(){LARGE_INTEGER x;QueryPerformanceCounter(&x);return (double)x.QuadPart/freq.QuadPart;}
Result replay(const Playlist&p,HANDLE cancel,Sink sink,bool pollStop=false);
bool nativeDispatch(void*,const Ev&e);
bool exportmacro(const WCHAR*path,const Playlist&p);
int macroMode(const WCHAR*path,bool verify,bool*handled);
