namespace LightSwitch
{
    /// <summary>Shorter display wording only; graph traversal and evidence selection remain in OfflineLabPartner.</summary>
    public static class PlainPartnerText
    {
        public static string NextStep(CausalLabModel m,int level)
        {
            if(m.Finished)return "You have finished this run. You can review your evidence or restart.";
            if(m.TestsUsed==0)return level==0?"Start with one blue-light test. What do you think the mouse will do?":"Choose blue, place a prediction card, then point your controller at a group and press the trigger.";
            if(!m.StageAComplete)return level==0?"Compare the same test in the other mouse. What changes when the mouse never learned fear?":"Touch the control chamber, use blue on the same group, and compare the two results.";
            if(!m.InStageB)return level==0?"You have a blue test and its control. What could turning a group OFF tell you?":"Open Stage B, try the tone alone, then compare it with amber on the same group.";
            return level==0?"Use your results to compare turning a group ON and OFF. Which claim can your tests support?":"Check blue in both mice and amber with the tone, then choose a claim supported by those results.";
        }
        public static string Template(string question,string key)
        {
            switch(question+"/"+key)
            {
                case "q_light/base":return "Blue light opens ChR2, a tiny gate in the cell, letting positive ions in to start a nerve signal.";
                case "q_chr2/base":return "ChR2 is a tiny light-opened gate from green algae. {discoverers} showed how it works.";
                case "q_control/base":return "The control mouse never learned fear, so comparing both mice checks whether learning matters.";
                case "q_control/control_missing":return "Have you tried the same light on {lit} in the control mouse?";
                case "q_control/control_done":return "In your test of {lit}, the control mouse {control_result}.";
                case "q_freeze/no_test":case "q_where/no_test":return "There is no test result yet. Can you try a group first?";
                case "q_freeze/froze_direct":return "The light on {lit} started the signal that made this mouse freeze. {control_tail}";
                case "q_freeze/froze_chain":return "The light on {lit} sent a signal through other groups to freezing. What happens in the control mouse?";
                case "q_freeze/blocked_control":return "This mouse did not freeze because it never learned fear. The route to freezing needs that learning.";
                case "q_freeze/no_route":return "This test showed {behaviour}, with no route from {lit} to freezing.";
                case "q_freeze/tone_froze":return "The tone reminded this mouse of its learned fear, so it froze.";
                case "q_freeze/tone_control":return "This mouse heard the tone but never learned fear, so it did not freeze.";
                case "q_freeze/amber_blocked":return "Amber kept {lit} quiet, stopping the signal that led to freezing. What does that tell you about needing these cells?";
                case "q_freeze/amber_nothing":return "Amber on {lit} left the mouse showing {behaviour}. Can you compare this with the tone alone?";
                case "q_freeze/mixed":return "Blue light and the tone were both on, so this test cannot separate their effects. Can you try one at a time?";
                case "q_where/reach":return "From {lit}, the signal reached {reach}.";
                case "q_where/reach_none":return "The signal from {lit} did not reach another group in this circuit.";
                case "q_where/closed_route":return "One route stays closed in the mouse that never learned fear.";
                case "q_where/weak_route":return "The link to {weak_reach} is too weak to start a signal on its own.";
                case "q_2005/base":return "{scientist}'s team added the light-opened gate ChR2 to nerve cells. Each blue pulse started a nerve signal.";
                case "q_amber/locked":return "Amber is available in Stage B. Can you first try blue light and its control?";
                case "q_amber/base":return "Amber keeps the lit cells quiet in this simplified model. Does freezing stop compared with the tone alone?";
                case "q_tone/locked":return "The tone is available in Stage B. Can you first try blue light and its control?";
                case "q_tone/base":return "The tone starts a sound signal and can bring back learned fear. The control mouse heard it too, but never learned fear.";
                default:return null;
            }
        }
    }
}
