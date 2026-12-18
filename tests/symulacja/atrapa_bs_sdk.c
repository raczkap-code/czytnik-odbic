// atrapa_bs_sdk.c - udawana biblioteka czytnika Suprema (BS_SDK.dll) do symulacji programu w Mono na Linuksie.
// Jeden czytnik ID 544652177, bez odbic. Konfiguracja sieci zwraca blad. Wywolania zapisuje do pliku z $STUBLOG.
#include <stdlib.h>
#include <time.h>
#include <string.h>
#include <stdio.h>
static void lg(const char*f){ FILE*x=fopen(getenv("STUBLOG")?getenv("STUBLOG"):"/dev/null","a"); if(x){fprintf(x,"%s\n",f);fclose(x);} }
int SetDllDirectoryW(const void*p){ lg("SetDllDirectory"); return 1; }
int SetDllDirectory(const void*p){ lg("SetDllDirectory"); return 1; }
int BS_InitSDK(){ lg("BS_InitSDK"); return 0; }
int BS_OpenSocket(const char*a,int port,int*h){ char b[200]; snprintf(b,200,"BS_OpenSocket %s %d",a,port); lg(b); if(strcmp(a,"127.0.0.1")) return -1; *h=7; return 0; }
int BS_CloseSocket(int h){ return 0; }
int BS_GetDeviceID(int h,unsigned*id,int*t){ *id=544652177u; *t=1; return 0; }
int BS_SetDeviceID(int h,unsigned id,int t){ return 0; }
int BS_GetLogCount(int h,int*c){ *c=0; return 0; }
int BS_GetTime(int h,int*t){ time_t n=time(0); struct tm l; localtime_r(&n,&l); *t=(int)(n+l.tm_gmtoff); return 0; }
int BS_SetTime(int h,int t){ lg("BS_SetTime"); return 0; }
int BS_ReadLog(int h,int s,int e,int*c,void*r){ *c=0; return 0; }
int BS_OpenInternalUDP(int*h){ *h=8; return 0; }
int BS_CloseInternalUDP(int h){ return 0; }
int BS_SearchDeviceInLAN(int h,int*n,unsigned*ids,int*ty,unsigned*ad){ lg("Search"); *n=1; ids[0]=544652177u; ty[0]=1; ad[0]=0x7f000001; return 0; }
int BS_ReadConfig(int h,int t,int*s,void*d){ return -1; }
int BS_WriteConfig(int h,int t,int s,void*d){ return -1; }
int BS_ReadConfigUDP(int h,unsigned a,unsigned i,int t,int*s,void*d){ return -1; }
int BS_WriteConfigUDP(int h,unsigned a,unsigned i,int t,int s,void*d){ return -1; }
int BS_ReadIPConfig(int h,void*c){ return -1; }
int BS_WriteIPConfig(int h,void*c){ return -1; }
