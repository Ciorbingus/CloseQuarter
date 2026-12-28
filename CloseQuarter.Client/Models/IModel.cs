using System.Numerics;
using Silk.NET.OpenGL;
using CloseQuarter.Client.Graphics;

namespace CloseQuarter.Client.Models;

public interface IModel : IDisposable
{
    void LoadTextures(GL gl, string bodyTexturePath, string? headTexturePath = null);
    void SetHeadLookPitch(float pitchDegrees);

    void AnimateIdle(float idleTime);
    void AnimateVictory(float time);
    void AnimateWalk(float walkTime, float speed = 10.0f);
    void AnimateJump();
    void AnimateCrouch();
    void AnimateSidestep(bool isLeft);
    void AnimateFrontDash();
    void AnimateBackDash();
    void AnimateDefending();
    void AnimateHit();
    void AnimateDownedFaceUp();
    void AnimateDownedFaceDown();
    void AnimateKnockedOut();
    void AnimateGettingUp(float progress);
    void ResetPose();

    void Render(MyShader shader, Matrix4x4 playerBaseMatrix, Matrix4x4 view, Matrix4x4 projection);
}