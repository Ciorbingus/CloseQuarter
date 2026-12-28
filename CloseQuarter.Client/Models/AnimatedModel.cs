using Silk.NET.OpenGL;
using System.Numerics;

using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.ModelComponents;

namespace CloseQuarter.Client.Models;

public class AnimatedModel : IModel
{
    public Torso Torso { private set; get; }
    public Head Head { private set; get; }
    public Arm LeftArm { private set; get; }
    public Arm RightArm { private set; get; }
    public Leg LeftLeg { private set; get; }
    public Leg RightLeg { private set; get; }

    public AnimatedModel(GL gl)
    {
        
    }

    public virtual void LoadTextures(GL gl, string bodyTexturePath, string? headTexturePath = null)
    {
        
    }

    public virtual void SetHeadLookPitch(float pitchDegrees)
    {
        
    }

    public virtual void AnimateIdle(float idleTime)
    {
        
    }

    public virtual void AnimateVictory(float time)
    {
        
    }

    public virtual void AnimateWalk(float walkTime, float speed = 10.0f)
    {
        
    }

    public virtual void AnimateJump()
    {
        
    }

    public virtual void AnimateCrouch()
    {
        
    }

    public virtual void AnimateSidestep(bool isLeft)
    {
    }

    public virtual void AnimateFrontDash()
    {
        
    }

    public virtual void AnimateBackDash()
    {
        
    }

    public virtual void AnimateDefending()
    {
        
    }

    public virtual void AnimateHit()
    {
       
    }

    public virtual void AnimateDownedFaceUp()
    {
       
    }

    public virtual void AnimateDownedFaceDown()
    {
        
    }

    public virtual void AnimateKnockedOut()
    {
        
    }

    public virtual void AnimateGettingUp(float progress)
    {
    
    }

    public virtual void ResetPose()
    {
    }


    public virtual void Render(MyShader shader, Matrix4x4 playerBaseMatrix, Matrix4x4 view, Matrix4x4 projection)
    {
    
    }

    public virtual void Dispose()
    {
      
    }
}