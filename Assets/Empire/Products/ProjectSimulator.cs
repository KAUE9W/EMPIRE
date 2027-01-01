using System;
using Empire.Core;

namespace Empire.Products
{
    /// <summary>
    /// Avança projetos de desenvolvimento por tick diário.
    /// </summary>
    public static class ProjectSimulator
    {
        public static void AdvanceDay(ProjectWorkItem project, float teamEffectiveness, Random rng)
        {
            if (project == null) return;
            if (project.Status != ProjectStatus.InProgress) return;

            project.ElapsedDays++;
            float planned = Math.Max(1, project.DurationDays);
            float daily = (100f / planned) * Clamp(0.2f, 2.0f, teamEffectiveness);

            if (rng != null && rng.NextDouble() < project.Risk * 0.03)
            {
                daily *= 0.3f;
                project.Log.Add(new ProjectEventLog { Date = DateTime.UtcNow, Message = "Atraso: problema técnico detectado." });
            }

            project.Progress = Clamp(0f, 100f, project.Progress + daily);
            project.Spent = new Money(project.Spent.Cents + (project.Budget.Cents / Math.Max(1, project.DurationDays)));

            if (project.Progress >= 100f || project.ElapsedDays >= project.DurationDays)
            {
                project.Progress = 100f;
                project.Quality = Clamp(10f, 100f, 35f + (teamEffectiveness * 45f) - (project.Risk * 15f));
                project.Status = project.Quality >= 25f ? ProjectStatus.Completed : ProjectStatus.Failed;
                project.Log.Add(new ProjectEventLog
                {
                    Date = DateTime.UtcNow,
                    Message = project.Status == ProjectStatus.Completed
                        ? $"Projeto concluído. Qualidade {project.Quality:0}."
                        : "Projeto falhou por baixa qualidade."
                });
            }
        }

        private static float Clamp(float min, float max, float value)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
