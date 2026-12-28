-keepattributes JavascriptInterface
-keepclassmembers class in.co.imcreative.mobile.ImcHardwareBridge {
    @android.webkit.JavascriptInterface <methods>;
}
-keep class in.co.imcreative.mobile.ImcBackgroundService { *; }
-keep class in.co.imcreative.mobile.ImcRemoteAccessibilityService { *; }
