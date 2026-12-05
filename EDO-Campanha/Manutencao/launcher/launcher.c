// Native x64 Windows launcher. No CRT, no network, no changes to files.
typedef unsigned long DWORD; typedef int BOOL; typedef unsigned short WCHAR; typedef void *HANDLE;
typedef struct { DWORD cb; WCHAR *lpReserved,*lpDesktop,*lpTitle; DWORD dwX,dwY,dwXSize,dwYSize,dwXCountChars,dwYCountChars,dwFillAttribute,dwFlags; unsigned short wShowWindow,cbReserved2; unsigned char *lpReserved2; HANDLE hStdInput,hStdOutput,hStdError; } STARTUPINFOW;
typedef struct { HANDLE hProcess,hThread; DWORD dwProcessId,dwThreadId; } PROCESS_INFORMATION;
__declspec(dllimport) DWORD __stdcall GetModuleFileNameW(HANDLE,WCHAR*,DWORD);
__declspec(dllimport) BOOL __stdcall CreateProcessW(const WCHAR*,WCHAR*,void*,void*,BOOL,DWORD,void*,const WCHAR*,STARTUPINFOW*,PROCESS_INFORMATION*);
__declspec(dllimport) BOOL __stdcall CloseHandle(HANDLE);
__declspec(dllimport) void __stdcall ExitProcess(DWORD);
__declspec(dllimport) int __stdcall MessageBoxW(HANDLE,const WCHAR*,const WCHAR*,unsigned int);
static WCHAR path[32768],work[32768],exe[32768],cmd[32768];
static STARTUPINFOW si; static PROCESS_INFORMATION pi;
static unsigned length(const WCHAR *s){unsigned n=0;while(s[n])++n;return n;}
static void fail(const WCHAR *s){MessageBoxW(0,s,L"EDO Campanha",0x10);ExitProcess(1);}
static void join(WCHAR *out,const WCHAR *base,const WCHAR *tail){unsigned a=length(base),b=length(tail);if(a+b+1>=32768)fail(L"Caminho muito longo. Extraia a campanha em uma pasta menor.");for(unsigned i=0;i<a;i++)out[i]=base[i];for(unsigned i=0;i<=b;i++)out[a+i]=tail[i];}
void mainCRTStartup(void){DWORD n=GetModuleFileNameW(0,path,32768);if(!n||n>=32768)fail(L"Nao foi possivel localizar a pasta da campanha.");while(n&&path[n-1]!=L'\\'&&path[n-1]!=L'/')--n;if(!n)fail(L"Pasta invalida.");path[n]=0;
 join(work,path,L"Campanha");join(exe,path,L"app-v0153-audio\\Campanha.exe");unsigned k=length(exe);if(k+3>=32768)fail(L"Caminho muito longo.");cmd[0]=L'"';for(unsigned i=0;i<k;i++)cmd[i+1]=exe[i];cmd[k+1]=L'"';cmd[k+2]=0;si.cb=sizeof(si);
 if(!CreateProcessW(exe,cmd,0,0,0,0,0,work,&si,&pi))fail(L"Nao foi possivel abrir a Campanha. Extraia o ZIP inteiro e mantenha as pastas Campanha e app-v0153-audio ao lado deste executavel. Verifique tambem o .NET 10 Desktop Runtime.");CloseHandle(pi.hThread);CloseHandle(pi.hProcess);ExitProcess(0);
}
