// ==WindhawkMod==
// @id              tageskalender
// @name            Tageskalender
// @description     Untermenü der Windows-10-Taskleistenuhr für den lokalen Tageskalender
// @version         1.1.2
// @author          Tageskalender
// @include         explorer.exe
// @architecture    x86-64
// @compilerOptions -lcomctl32 -lgdi32 -ladvapi32
// ==/WindhawkMod==
#include <windows.h>
#include <stdio.h>
#include <commctrl.h>

namespace {
constexpr UINT first=0x6C50;
#ifdef MENU_TEST
UINT seen=0;
constexpr wchar_t prefix[]=L"Local\\Tageskalender_Test_Design_";
#else
constexpr wchar_t prefix[]=L"Local\\Tageskalender_9DE7B021_Aktion_";
#endif
const bool german = PRIMARYLANGID(GetUserDefaultUILanguage()) == LANG_GERMAN;
const wchar_t* labels[]={german ? L"Kalender öffnen" : L"Open calendar",german ? L"Neuer Termin" : L"New event",german ? L"Einstellungen" : L"Settings",german ? L"Kalender beenden" : L"Quit calendar"};

struct MenuStyle {
    UINT dpi;
    COLORREF background, foreground, hover, divider;
    HBRUSH brush;
    HFONT font;
    int width;
    int px(int v) const {return MulDiv(v,dpi,96);}
    explicit MenuStyle(HWND owner):dpi(GetDpiForWindow(owner)){
        if(!dpi)dpi=96;
        DWORD light=0, size=sizeof(light);
        RegGetValueW(HKEY_CURRENT_USER,L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",
                     L"SystemUsesLightTheme",RRF_RT_REG_DWORD,nullptr,&light,&size);
        background=light?RGB(249,249,249):RGB(43,43,43);
        foreground=light?RGB(20,20,20):RGB(255,255,255);
        hover=light?RGB(225,225,225):RGB(65,65,65);
        divider=light?RGB(167,167,167):RGB(128,128,128);
#ifdef MENU_TEST
        background=RGB(43,43,43);foreground=RGB(255,255,255);
        hover=RGB(65,65,65);divider=RGB(128,128,128);
#endif
        brush=CreateSolidBrush(background);
        NONCLIENTMETRICSW metrics{sizeof(metrics)};
        SystemParametersInfoForDpi(SPI_GETNONCLIENTMETRICS,sizeof(metrics),&metrics,0,dpi);
        font=CreateFontIndirectW(&metrics.lfMenuFont);
        width=px(204);
        HDC dc=GetDC(owner);
        if(dc){
            HGDIOBJ old=SelectObject(dc,font);
            for(auto label:labels){
                SIZE s{};
                if(GetTextExtentPoint32W(dc,label,lstrlenW(label),&s) && s.cx+px(65)>width)
                    width=s.cx+px(65);
            }
            SelectObject(dc,old);ReleaseDC(owner,dc);
        }
    }
    ~MenuStyle(){DeleteObject(font);DeleteObject(brush);}
    bool apply(HMENU menu){
        HIGHCONTRASTW hc{sizeof(hc)};
        if(!font||!brush||(SystemParametersInfoW(SPI_GETHIGHCONTRAST,sizeof(hc),&hc,0)&&(hc.dwFlags&HCF_HIGHCONTRASTON)))return false;
        MENUINFO info{sizeof(info)};
        info.fMask=MIM_BACKGROUND|MIM_STYLE;info.hbrBack=brush;info.dwStyle=MNS_NOCHECK;
        if(!SetMenuInfo(menu,&info))return false;
        for(int pos=0;pos<5;pos++){
            MENUITEMINFOW item{sizeof(item)};
            item.fMask=MIIM_FTYPE|MIIM_DATA;
            item.fType=MFT_OWNERDRAW|(pos==3?MFT_SEPARATOR:0);
            item.dwItemData=reinterpret_cast<ULONG_PTR>(&tokens[pos]);
            if(!SetMenuItemInfoW(menu,pos,TRUE,&item))return false;
        }
        return true;
    }
    char tokens[5]{};
    int index(ULONG_PTR token)const{
        for(int i=0;i<5;i++)if(token==reinterpret_cast<ULONG_PTR>(&tokens[i]))return i;
        return -1;
    }
    bool measure(MEASUREITEMSTRUCT& m) const{
        if(m.CtlType!=ODT_MENU)return false;
        int pos=index(m.itemData);if(pos<0)return false;
        m.itemWidth=width;
        m.itemHeight=px(pos==3?9:(pos==0||pos==4?40:32));
        return true;
    }
    bool paint(DRAWITEMSTRUCT& d) const{
        if(d.CtlType!=ODT_MENU)return false;
        int pos=index(d.itemData);if(pos<0)return false;
#ifdef MENU_TEST
        seen|=1u<<pos;
        printf("Item %d: %ld,%ld - %ld,%ld\n",pos,d.rcItem.left,d.rcItem.top,d.rcItem.right,d.rcItem.bottom);
#endif
        HDC dc=d.hDC;int saved=SaveDC(dc);
        RECT r=d.rcItem;
        FillRect(dc,&r,brush);
        if(pos==3){
            r.left+=px(10);r.right-=px(10);
            r.top=(r.top+r.bottom)/2;r.bottom=r.top+px(1);
            SetDCBrushColor(dc,divider);
            FillRect(dc,&r,(HBRUSH)GetStockObject(DC_BRUSH));
        }else{
            if(pos==0)r.top+=px(8);
            if(pos==4)r.bottom-=px(8);
            if(d.itemState&(ODS_SELECTED|ODS_HOTLIGHT)){
                SetDCBrushColor(dc,hover);
                FillRect(dc,&r,(HBRUSH)GetStockObject(DC_BRUSH));
            }
            SetTextColor(dc,foreground);SetBkMode(dc,TRANSPARENT);
            SelectObject(dc,font);r.left+=px(34);
            DrawTextW(dc,labels[pos==4?3:pos],-1,&r,DT_LEFT|DT_VCENTER|DT_SINGLELINE|DT_NOPREFIX);
        }
        if(saved)RestoreDC(dc,saved);
        return true;
    }
};

HANDLE action(int n){
    wchar_t eventName[80];
    lstrcpyW(eventName,prefix);
    int len=lstrlenW(eventName);eventName[len]=L'0'+n;eventName[len+1]=0;
    return OpenEventW(EVENT_MODIFY_STATE,FALSE,eventName);
}
bool sendAction(UINT id){
    if(id<first || id>=first+4)return false;
    HANDLE h=action(id-first);
    if(h){SetEvent(h);CloseHandle(h);}
    return true;
}
bool onClock(POINT pt){
    HWND w=WindowFromPoint(pt);
    wchar_t name[80]={};
    if(!GetClassNameW(w,name,80))return false;
    if(lstrcmpW(name,L"TrayClockWClass") && lstrcmpW(name,L"ClockButton"))return false;
    return GetClassNameW(GetAncestor(w,GA_ROOT),name,80) &&
        (!lstrcmpW(name,L"Shell_TrayWnd") || !lstrcmpW(name,L"Shell_SecondaryTrayWnd"));
}
HMENU addCalendar(HMENU base){
    int count=GetMenuItemCount(base);
    if(count<2)return nullptr;
    for(UINT id=first;id<first+4;id++)if(GetMenuState(base,id,MF_BYCOMMAND)!=UINT(-1))return nullptr;
    HANDLE status=action(0);
    if(!status)return nullptr;
    CloseHandle(status);
    HMENU sub=CreatePopupMenu();
    if(!sub)return nullptr;
    for(UINT i=0;i<4;i++){
        if((i==3 && !AppendMenuW(sub,MF_SEPARATOR,0,nullptr))||
           !AppendMenuW(sub,MF_STRING,first+i,labels[i])){
            DestroyMenu(sub);return nullptr;
        }
    }
    // Place immediately after Toolbars, before the first separator.
    UINT index=GetSubMenu(base,0)?1:0;
    if(!InsertMenuW(base,index,MF_BYPOSITION|MF_POPUP|MF_STRING,
                    reinterpret_cast<UINT_PTR>(sub),L"Tageskalender")){
        DestroyMenu(sub);return nullptr;
    }
    return sub;
}
void detach(HMENU base, HMENU sub){
    for(int i=GetMenuItemCount(base)-1;i>=0;i--){
        if(GetSubMenu(base,i)==sub){DeleteMenu(base,i,MF_BYPOSITION);return;}
    }
}
LRESULT CALLBACK commands(HWND w,UINT msg,WPARAM wp,LPARAM lp,UINT_PTR key,DWORD_PTR data){
    auto style=reinterpret_cast<MenuStyle*>(data);
    if(msg==WM_MEASUREITEM && lp && style->measure(*reinterpret_cast<MEASUREITEMSTRUCT*>(lp)))return TRUE;
    if(msg==WM_DRAWITEM && lp && style->paint(*reinterpret_cast<DRAWITEMSTRUCT*>(lp)))return TRUE;
    if(msg==WM_COMMAND && !lp && HIWORD(wp)==0 && sendAction(LOWORD(wp)))return 0;
    if(msg==WM_NCDESTROY)RemoveWindowSubclass(w,commands,key);
    return DefSubclassProc(w,msg,wp,lp);
}
thread_local bool active=false;
template<class Show> BOOL showMenu(HMENU base,UINT flags,int x,int y,HWND owner,Show show){
    if(active || !owner || GetWindowThreadProcessId(owner,nullptr)!=GetCurrentThreadId())return show(flags);
    POINT p{};
    if(!onClock({x,y}) && !(GetCursorPos(&p)&&onClock(p)))return show(flags);
    const bool returns=(flags & TPM_RETURNCMD)!=0;
    if(!returns && (flags&TPM_NONOTIFY))return show(flags);
    HMENU sub=addCalendar(base);
    if(!sub)return show(flags);
    active=true;
    // For ordinary menus forward the native selection back to the owner.
    // Leave notification flags unchanged for Explorer's own command handling.
    UINT_PTR key=reinterpret_cast<UINT_PTR>(sub);
    MenuStyle style(owner);
    if(!SetWindowSubclass(owner,commands,key,reinterpret_cast<DWORD_PTR>(&style))){
        detach(base,sub);active=false;return show(flags);
    }
    style.apply(sub);
    BOOL result=show(flags);
    RemoveWindowSubclass(owner,commands,key);
    detach(base,sub);active=false;
    if(returns && sendAction(static_cast<UINT>(result)))return 0;
    return result;
}
decltype(&TrackPopupMenu) orig;
decltype(&TrackPopupMenuEx) origEx;
BOOL WINAPI popup(HMENU m,UINT f,int x,int y,int r,HWND w,const RECT* rect){
    return showMenu(m,f,x,y,w,[&](UINT flags){return orig(m,flags,x,y,r,w,rect);});
}
BOOL WINAPI popupEx(HMENU m,UINT f,int x,int y,HWND w,LPTPMPARAMS info){
    return showMenu(m,f,x,y,w,[&](UINT flags){return origEx(m,flags,x,y,w,info);});
}
}
#ifndef MENU_TEST
BOOL Wh_ModInit(){
    return Wh_SetFunctionHook((void*)TrackPopupMenu,(void*)popup,(void**)&orig) &&
           Wh_SetFunctionHook((void*)TrackPopupMenuEx,(void*)popupEx,(void**)&origEx);
}
#else
HMENU testing;
LRESULT CALLBACK testProc(HWND w,UINT msg,WPARAM wp,LPARAM lp){
    if(msg==WM_TIMER){
        KillTimer(w,1);
        for(int i=0;i<5;i++){
            RECT r{};
            if(GetMenuItemRect(w,testing,i,&r))
                printf("Row %d: %ld x %ld\n",i,r.right-r.left,r.bottom-r.top);
        }
        EndMenu();return 0;
    }
    return DefWindowProcW(w,msg,wp,lp);
}
int main(){
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    HANDLE events[4];
    for(int n=0;n<4;n++){
        wchar_t name[80];lstrcpyW(name,prefix);int len=lstrlenW(name);
        name[len]=L'0'+n;name[len+1]=0;
        events[n]=CreateEventW(nullptr,FALSE,FALSE,name);
        if(!events[n] || GetLastError()==ERROR_ALREADY_EXISTS)return 10;
    }
    HMENU base=CreatePopupMenu(),toolbar=CreatePopupMenu();
    AppendMenuW(base,MF_POPUP,reinterpret_cast<UINT_PTR>(toolbar),L"Symbolleisten");
    AppendMenuW(base,MF_SEPARATOR,0,nullptr);
    AppendMenuW(base,MF_STRING,413,L"Datum/Uhrzeit ändern");
    HMENU sub=addCalendar(base);
    if(!sub||GetSubMenu(base,1)!=sub||GetMenuItemCount(sub)!=5)return 11;
    WNDCLASSW wc{};wc.hInstance=GetModuleHandleW(nullptr);wc.lpfnWndProc=testProc;
    wc.lpszClassName=L"TageskalenderLayouttest";
    RegisterClassW(&wc);
    HWND owner=CreateWindowW(wc.lpszClassName,L"",WS_POPUP,0,0,1,1,nullptr,nullptr,wc.hInstance,nullptr);
    MenuStyle style(owner);testing=sub;
    if(!owner||!SetWindowSubclass(owner,commands,11,reinterpret_cast<DWORD_PTR>(&style))||!style.apply(sub))return 14;
    SetTimer(owner,1,220,nullptr);
    TrackPopupMenuEx(sub,TPM_RETURNCMD|TPM_NONOTIFY,50,50,owner,nullptr);
    RemoveWindowSubclass(owner,commands,11);DestroyWindow(owner);
    printf("Drawn %u\n",seen);if(seen!=31)return 15;
    for(int n=0;n<4;n++){
        if(!sendAction(GetMenuItemID(sub,n==3?4:n))||WaitForSingleObject(events[n],100)!=WAIT_OBJECT_0)return 12;
        CloseHandle(events[n]);
    }
    detach(base,sub);
    if(GetMenuItemCount(base)!=3||GetSubMenu(base,0)!=toolbar||GetMenuItemID(base,2)!=413)return 13;
    DestroyMenu(base);return 0;
}
#endif
