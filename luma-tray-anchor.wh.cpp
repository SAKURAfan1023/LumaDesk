// ==WindhawkMod==
// @id              luma-tray-anchor
// @name            Luma Tray Anchor
// @description     Place hidden icons and the input switcher above the clicked primary taskbar button before display.
// @version         1.1
// @author          LumaDesk
// @include         explorer.exe
// @architecture    x86-64
// @compilerOptions -lcomctl32
// ==/WindhawkMod==

#include <windhawk_utils.h>
#include <atomic>

namespace {
std::atomic<bool> stopping{false};
decltype(&CreateWindowExW) createOriginal;

bool IsPopup(HWND hwnd, LPCWSTR wanted) {
    DWORD pid = 0;
    GetWindowThreadProcessId(hwnd, &pid);
    if (pid != GetCurrentProcessId()) return false;
    wchar_t cls[64]{};
    if (!GetClassNameW(hwnd, cls, ARRAYSIZE(cls))) return false;
    return wcscmp(cls,wanted) == 0;
}

// Amend the pending placement in place. Never show, hide, or move a painted window.
void Anchor(HWND hwnd, WINDOWPOS& pos) {
    if ((pos.flags & SWP_HIDEWINDOW) ||
        ((pos.flags & SWP_NOMOVE) && !(pos.flags & SWP_SHOWWINDOW) &&
         (pos.flags & SWP_NOSIZE))) return;
    POINT pt;
    if (!GetCursorPos(&pt)) return;
    MONITORINFO mi{sizeof(mi)};
    HMONITOR monitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONULL);
    if (!monitor || !GetMonitorInfoW(monitor,&mi) ||
        !(mi.dwFlags & MONITORINFOF_PRIMARY) || pt.y < mi.rcWork.bottom) return;
    RECT bar, old;
    HWND tray = FindWindowW(L"Shell_TrayWnd",nullptr);
    if (!tray || !GetWindowRect(tray,&bar) || !PtInRect(&bar,pt) ||
        !GetWindowRect(hwnd,&old)) return;
    const RECT& area = mi.rcWork;
    LONG w = (pos.flags & SWP_NOSIZE) || pos.cx <= 0 ? old.right-old.left : pos.cx;
    LONG h = (pos.flags & SWP_NOSIZE) || pos.cy <= 0 ? old.bottom-old.top : pos.cy;
    LONG y = (pos.flags & SWP_NOMOVE) ? old.top : pos.y;
    LONG left = (pos.flags & SWP_NOMOVE) ? old.left : pos.x;
    LONG gap = std::max(4L,(mi.rcMonitor.bottom-area.bottom)/10);
    if (w < 32 || w >= area.right-area.left-2*gap || h < 24 ||
        h > area.bottom-area.top || left <= area.left-w || left >= area.right ||
        y < area.bottom-h-160 || y >= mi.rcMonitor.bottom) return;
    pos.x = std::clamp(pt.x-w/2,area.left+gap,area.right-w-gap);
    pos.y = y > area.bottom-h ? std::max(area.top,area.bottom-h-gap) : y;
    pos.flags &= ~SWP_NOMOVE;
}

// The language switcher can skip WM_WINDOWPOSCHANGING. Intercept its
// original placement, preserving the shell's Y animation and all flags.
decltype(&SetWindowPos) setOriginal;
BOOL WINAPI PlaceInput(HWND hwnd, HWND after, int x, int y, int cx, int cy, UINT flags) {
    if (!(flags & (SWP_NOMOVE | SWP_HIDEWINDOW)) && hwnd && !stopping.load() &&
        IsPopup(hwnd,L"Shell_InputSwitchTopLevelWindow")) {
        POINT pt;
        RECT bar, old;
        MONITORINFO mi{sizeof(mi)};
        HWND tray = FindWindowW(L"Shell_TrayWnd",nullptr);
        if (tray && GetCursorPos(&pt) && GetWindowRect(tray,&bar) &&
            PtInRect(&bar,pt) && GetWindowRect(hwnd,&old) &&
            GetMonitorInfoW(MonitorFromPoint(pt,MONITOR_DEFAULTTONULL),&mi) &&
            (mi.dwFlags & MONITORINFOF_PRIMARY) && pt.y >= mi.rcWork.bottom) {
            LONG width = (flags & SWP_NOSIZE) || cx <= 0 ? old.right-old.left : cx;
            LONG gap = std::max(4L,(mi.rcMonitor.bottom-mi.rcWork.bottom)/10);
            LONG lo = mi.rcWork.left+gap, hi = mi.rcWork.right-gap-width;
            if (width >= 32 && hi >= lo && x >= mi.rcMonitor.left-width &&
                x < mi.rcMonitor.right)
                x = std::clamp(pt.x-width/2,lo,hi);
        }
    }
    return setOriginal(hwnd,after,x,y,cx,cy,flags);
}

LRESULT CALLBACK TrayProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp, DWORD_PTR) {
    LRESULT result = DefSubclassProc(hwnd,msg,wp,lp);
    if (msg == WM_WINDOWPOSCHANGING && lp && !stopping.load())
        Anchor(hwnd,*reinterpret_cast<WINDOWPOS*>(lp));
    return result;
}

BOOL CALLBACK Visit(HWND hwnd, LPARAM remove) {
    if (IsPopup(hwnd,L"TopLevelWindowForOverflowXamlIsland")) {
        if (remove)
            WindhawkUtils::RemoveWindowSubclassFromAnyThread(hwnd,TrayProc);
        else if (!stopping.load())
            WindhawkUtils::SetWindowSubclassFromAnyThread(hwnd,TrayProc,0);
    }
    return TRUE;
}

HWND WINAPI CreatePopup(DWORD ex, LPCWSTR cls, LPCWSTR name, DWORD style,
                        int x, int y, int w, int h, HWND parent, HMENU menu,
                        HINSTANCE instance, LPVOID param) {
    HWND hwnd = createOriginal(ex,cls,name,style,x,y,w,h,parent,menu,instance,param);
    if (hwnd && !(style & WS_CHILD)) {
        DWORD error = GetLastError();
        Visit(hwnd,0);
        SetLastError(error);
    }
    return hwnd;
}
}

BOOL Wh_ModInit() {
    return WindhawkUtils::SetFunctionHook(CreateWindowExW,CreatePopup,&createOriginal) &&
           WindhawkUtils::SetFunctionHook(SetWindowPos,PlaceInput,&setOriginal);
}

void Wh_ModAfterInit() {
    EnumWindows(Visit,0);
}

void Wh_ModBeforeUninit() {
    stopping.store(true);
    EnumWindows(Visit,1);
}

