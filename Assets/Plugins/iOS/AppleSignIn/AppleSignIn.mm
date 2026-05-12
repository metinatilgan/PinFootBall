#import <AuthenticationServices/AuthenticationServices.h>
#import <UIKit/UIKit.h>
#import <objc/runtime.h>

typedef void (*AppleSignInCallback)(int requestId, const char* idToken, const char* rawNonce, const char* error);

API_AVAILABLE(ios(13.0))
@interface PinFootballAppleSignInDelegate : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding>
@property (nonatomic, assign) int requestId;
@property (nonatomic, copy) NSString *rawNonce;
@property (nonatomic, assign) AppleSignInCallback callback;
@end

@implementation PinFootballAppleSignInDelegate

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController *)controller API_AVAILABLE(ios(13.0))
{
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes)
    {
        if (![scene isKindOfClass:[UIWindowScene class]])
            continue;
        UIWindowScene *windowScene = (UIWindowScene *)scene;
        for (UIWindow *window in windowScene.windows)
        {
            if (window.isKeyWindow)
                return window;
        }
        if (windowScene.windows.firstObject != nil)
            return windowScene.windows.firstObject;
    }
    return UIApplication.sharedApplication.windows.firstObject;
}

- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithAuthorization:(ASAuthorization *)authorization API_AVAILABLE(ios(13.0))
{
    if (![authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]])
    {
        if (self.callback)
            self.callback(self.requestId, NULL, NULL, "Unexpected credential type from Apple Sign-In.");
        return;
    }

    ASAuthorizationAppleIDCredential *credential = (ASAuthorizationAppleIDCredential *)authorization.credential;
    NSString *idTokenString = nil;
    if (credential.identityToken != nil)
        idTokenString = [[NSString alloc] initWithData:credential.identityToken encoding:NSUTF8StringEncoding];

    if (idTokenString.length == 0)
    {
        if (self.callback)
            self.callback(self.requestId, NULL, NULL, "Apple Sign-In returned an empty identity token.");
        return;
    }

    if (self.callback)
        self.callback(self.requestId, idTokenString.UTF8String, self.rawNonce.UTF8String, NULL);
}

- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithError:(NSError *)error API_AVAILABLE(ios(13.0))
{
    if (self.callback == NULL)
        return;

    NSString *message = error.localizedDescription ?: @"Apple Sign-In failed.";
    self.callback(self.requestId, NULL, NULL, message.UTF8String);
}

@end

extern "C" void PinFootball_AppleSignIn_Request(int requestId, const char *hashedNonceUtf8, const char *rawNonceUtf8, AppleSignInCallback callback)
{
    if (callback == NULL)
        return;

    if (@available(iOS 13.0, *))
    {
        NSString *hashedNonce = hashedNonceUtf8 != NULL ? [NSString stringWithUTF8String:hashedNonceUtf8] : @"";
        NSString *rawNonce = rawNonceUtf8 != NULL ? [NSString stringWithUTF8String:rawNonceUtf8] : @"";

        ASAuthorizationAppleIDProvider *provider = [[ASAuthorizationAppleIDProvider alloc] init];
        ASAuthorizationAppleIDRequest *request = [provider createRequest];
        request.requestedScopes = @[ ASAuthorizationScopeFullName, ASAuthorizationScopeEmail ];
        request.nonce = hashedNonce;

        PinFootballAppleSignInDelegate *delegate = [[PinFootballAppleSignInDelegate alloc] init];
        delegate.requestId = requestId;
        delegate.rawNonce = rawNonce;
        delegate.callback = callback;

        ASAuthorizationController *controller = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[ request ]];
        controller.delegate = delegate;
        controller.presentationContextProvider = delegate;

        // Keep the delegate alive until the controller calls back.
        objc_setAssociatedObject(controller, "PinFootballAppleSignInDelegate", delegate, OBJC_ASSOCIATION_RETAIN_NONATOMIC);

        [controller performRequests];
    }
    else
    {
        callback(requestId, NULL, NULL, "Apple Sign-In requires iOS 13.0 or newer.");
    }
}
