namespace HRM.TalentManagement.Domain.Constants;

public static class TalentPermissions
{
    public const string View = "Talent.View";
    public const string ViewOwn = "Talent.ViewOwn";
    public const string ViewTeam = "Talent.ViewTeam";
    public const string ViewDepartment = "Talent.ViewDepartment";
    public const string ViewOrganisation = "Talent.ViewOrganisation";
    public const string ManageFrameworks = "Talent.ManageFrameworks";
    public const string ManageCycles = "Talent.ManageCycles";
    public const string SubmitAssessment = "Talent.SubmitAssessment";
    public const string ViewConfidentialFeedback = "Talent.ViewConfidentialFeedback";
    public const string Calibrate = "Talent.Calibrate";
    public const string Approve = "Talent.Approve";
    public const string Finalise = "Talent.Finalise";
    public const string Reopen = "Talent.Reopen";
    public const string ManageDevelopmentPlans = "Talent.ManageDevelopmentPlans";
    public const string ManageSuccession = "Talent.ManageSuccession";
    public const string Export = "Talent.Export";
    public const string ViewAnalytics = "Talent.ViewAnalytics";

    public static readonly IReadOnlyList<(int RoleId, string Key, string Name, string Description)> AllDefinitions =
    [
        (720, View, "View Talent Module", "Access the Talent and Performance Management module within authorised scope."),
        (721, ViewOwn, "View Own Talent Profile", "Access own self-assessments, approved evaluations, career aspirations, and development plans."),
        (722, ViewTeam, "View Team Talent", "View talent distributions, assessments, and development progress for supervised teams."),
        (723, ViewDepartment, "View Department Talent", "View talent distributions, assessments, and analytics within authorised departments/divisions."),
        (724, ViewOrganisation, "View Organisation Talent", "View organisation-wide talent matrix placements, cycles, and summaries."),
        (725, ManageFrameworks, "Manage Assessment Frameworks", "Create, version, and configure performance/potential criteria, weights, rating scales, and 9-Box rules."),
        (726, ManageCycles, "Manage Talent Assessment Cycles", "Create, publish, monitor, archive, or cancel talent assessment cycles and assign evaluators."),
        (727, SubmitAssessment, "Submit Talent Assessments", "Complete and submit assigned performance, potential, 360-degree, or HR evaluations."),
        (728, ViewConfidentialFeedback, "View Confidential Evaluator Feedback", "Access raw multi-source and confidential feedback where anonymity rules are satisfied."),
        (729, Calibrate, "Calibrate Talent Assessments", "Participate in calibration sessions and propose documented score or placement adjustments."),
        (730, Approve, "Approve Talent Assessments & Plans", "Review and approve calibrated assessments, adjustments, and individual development plans."),
        (731, Finalise, "Finalise Talent Assessments", "Finalise approved assessments and lock official point-in-time 9-Box placements."),
        (732, Reopen, "Reopen Talent Assessments", "Reopen submitted or finalised assessments under controlled audit justification."),
        (733, ManageDevelopmentPlans, "Manage Individual Development Plans", "Create, assign, review, and approve employee Individual Development Plans (IDPs)."),
        (734, ManageSuccession, "Manage Critical Roles & Succession", "Configure critical positions, nominate potential successors, and record readiness assessments."),
        (735, Export, "Export Talent Reports", "Export authorised PDF and Excel talent, matrix, calibration, development, and succession reports."),
        (736, ViewAnalytics, "View Talent Analytics", "Access workforce talent analytics, score distributions, consistency metrics, and historical movement.")
    ];
}

public static class TalentDimensions
{
    public const string Performance = "Performance";
    public const string Potential = "Potential";
}

public static class TalentBands
{
    public const string Unclassified = "Unclassified";
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
}

public static class TalentRatingStates
{
    public const string Rated = "Rated";
    public const string NotApplicable = "NotApplicable";
    public const string NotAssessed = "NotAssessed";
    public const string InsufficientEvidence = "InsufficientEvidence";
}

public static class TalentEvaluatorSources
{
    public const string SystemEvidence = "SystemEvidence";
    public const string DirectSupervisor = "DirectSupervisor";
    public const string ReportingOfficer = "ReportingOfficer";
    public const string TeamManager = "TeamManager";
    public const string HeadOfDepartment = "HeadOfDepartment";
    public const string ProjectManager = "ProjectManager";
    public const string PeerEvaluator = "PeerEvaluator";
    public const string Subordinate = "Subordinate";
    public const string SelfAssessment = "SelfAssessment";
    public const string HrEvaluator = "HrEvaluator";
    public const string ExternalEvaluator = "ExternalEvaluator";

    public static bool Is360Source(string source) =>
        source is PeerEvaluator or Subordinate or ProjectManager or ExternalEvaluator;
}

public static class TalentCycleTypes
{
    public const string Annual = "Annual";
    public const string SemiAnnual = "SemiAnnual";
    public const string Quarterly = "Quarterly";
    public const string Probation = "Probation";
    public const string ProjectCompletion = "ProjectCompletion";
    public const string DevelopmentReview = "DevelopmentReview";
    public const string PromotionReadiness = "PromotionReadiness";
    public const string Custom = "Custom";

    public static readonly string[] All =
    [
        Annual, SemiAnnual, Quarterly, Probation, ProjectCompletion, DevelopmentReview, PromotionReadiness, Custom
    ];
}

public static class TalentCycleStatuses
{
    public const string Draft = "Draft";
    public const string Published = "Published";
    public const string InProgress = "InProgress";
    public const string Submitted = "Submitted";
    public const string Calibration = "Calibration";
    public const string PendingApproval = "PendingApproval";
    public const string Approved = "Approved";
    public const string Finalised = "Finalised";
    public const string Archived = "Archived";
    public const string Cancelled = "Cancelled";
}

public static class TalentAssessmentStatuses
{
    public const string PendingAssessment = "PendingAssessment";
    public const string Draft = "Draft";
    public const string InProgress = "InProgress";
    public const string Submitted = "Submitted";
    public const string InsufficientEvidence = "InsufficientEvidence";
    public const string Calibration = "Calibration";
    public const string PendingApproval = "PendingApproval";
    public const string Approved = "Approved";
    public const string Finalised = "Finalised";
    public const string Acknowledged = "Acknowledged";
    public const string Reopened = "Reopened";
    public const string Cancelled = "Cancelled";
}

public static class TalentCareerPathways
{
    public const string Leadership = "Leadership";
    public const string Management = "Management";
    public const string TechnicalSpecialist = "TechnicalSpecialist";
    public const string ProfessionalSpecialist = "ProfessionalSpecialist";
    public const string ResearchAndInnovation = "ResearchAndInnovation";
    public const string ProjectManagement = "ProjectManagement";
    public const string OperationalManagement = "OperationalManagement";
    public const string Custom = "Custom";

    public static readonly string[] All =
    [
        Leadership, Management, TechnicalSpecialist, ProfessionalSpecialist,
        ResearchAndInnovation, ProjectManagement, OperationalManagement, Custom
    ];
}

public static class TalentReadinessStatuses
{
    public const string ReadyNow = "ReadyNow";
    public const string ReadyWithinOneYear = "ReadyWithinOneYear";
    public const string ReadyOneToThreeYears = "ReadyOneToThreeYears";
    public const string LongTermDevelopment = "LongTermDevelopment";
    public const string InsufficientEvidence = "InsufficientEvidence";

    public static readonly string[] All =
    [
        ReadyNow, ReadyWithinOneYear, ReadyOneToThreeYears, LongTermDevelopment, InsufficientEvidence
    ];
}

public sealed record DefaultMatrixBoxDefinition(
    int BoxNumber,
    string Code,
    string Name,
    string PerformanceBand,
    string PotentialBand,
    string ColorHex,
    string BadgeClass,
    string Description,
    IReadOnlyList<string> DefaultDevelopmentRecommendations);

public sealed record DefaultCriterionDefinition(
    string Code,
    string Dimension,
    string Name,
    decimal WeightPercent,
    string Description,
    bool IsMandatory,
    bool RequiresEvidenceOnExtreme,
    IReadOnlyDictionary<int, string> BehavioralAnchors);

public static class TalentDefaults
{
    public const decimal DefaultLowUpperThreshold = 60.00m;
    public const decimal DefaultHighLowerThreshold = 80.00m;
    public const int DefaultMaxRating = 5;
    public const int DefaultMinPeerRespondents = 3;

    public static readonly IReadOnlyList<(int Rating, string Label, string Guidance)> DefaultRatingScale =
    [
        (1, "Significantly Below Expectations", "Performance or demonstrated capability consistently falls well short of role standards; immediate structured intervention required."),
        (2, "Below Expectations", "Meets some requirements but shows recurring gaps in consistency, quality, or independent execution."),
        (3, "Meets Expectations", "Consistently fulfills all core job accountabilities, professional standards, and expected behavioural competencies."),
        (4, "Exceeds Expectations", "Frequently delivers above standard in quality, initiative, and impact across complex responsibilities."),
        (5, "Consistently Exceeds Expectations", "Exemplary, sustained excellence serving as an institutional benchmark with measurable organisational impact.")
    ];

    public static readonly IReadOnlyList<(string Source, decimal PerformanceWeight, decimal PotentialWeight, bool IncludeInScore)> DefaultSourceWeights =
    [
        (TalentEvaluatorSources.SystemEvidence, 40m, 20m, true),
        (TalentEvaluatorSources.DirectSupervisor, 35m, 35m, true),
        (TalentEvaluatorSources.HeadOfDepartment, 15m, 25m, true),
        (TalentEvaluatorSources.PeerEvaluator, 10m, 20m, true),
        (TalentEvaluatorSources.SelfAssessment, 0m, 0m, false)
    ];

    public static readonly IReadOnlyList<DefaultMatrixBoxDefinition> MatrixBoxes =
    [
        new(1, "BOX_1", "Box 1 – Performance Support Required", TalentBands.Low, TalentBands.Low, "#ef4444", "bg-rose-100 text-rose-800 border-rose-200",
            "Current performance and demonstrated potential are below expected role benchmarks; structured coaching and clear improvement targets are needed.",
            [
                "Identify performance barriers and operational blockers.",
                "Establish measurable short-cycle improvement objectives.",
                "Provide structured coaching and appropriate supervisor support.",
                "Schedule formal 30/60/90-day follow-up reviews."
            ]),
        new(2, "BOX_2", "Box 2 – Effective Contributor", TalentBands.Medium, TalentBands.Low, "#f59e0b", "bg-amber-100 text-amber-800 border-amber-200",
            "Delivers steady, reliable results in current scope while best suited to deepening mastery within current level.",
            [
                "Strengthen existing core job competencies.",
                "Provide targeted role-specific development.",
                "Establish achievable operational improvement objectives."
            ]),
        new(3, "BOX_3", "Box 3 – Expert Performer", TalentBands.High, TalentBands.Low, "#3b82f6", "bg-blue-100 text-blue-800 border-blue-200",
            "Highly dependable domain specialist delivering strong results in current role; critical institutional knowledge holder.",
            [
                "Provide specialist career pathways without forcing managerial transition.",
                "Recognise deep technical and institutional expertise.",
                "Assign mentoring and knowledge-sharing responsibilities.",
                "Provide advanced specialist professional development."
            ]),
        new(4, "BOX_4", "Box 4 – Inconsistent Performance", TalentBands.Low, TalentBands.Medium, "#f97316", "bg-orange-100 text-orange-800 border-orange-200",
            "Shows capability for growth, but current output is uneven due to transition, role fit, or skill gaps.",
            [
                "Identify root causes of performance variation.",
                "Provide targeted mentoring and clearer task structure.",
                "Establish clear, measurable performance expectations."
            ]),
        new(5, "BOX_5", "Box 5 – Core Talent", TalentBands.Medium, TalentBands.Medium, "#06b6d4", "bg-cyan-100 text-cyan-800 border-cyan-200",
            "Dependable backbone of the organisation meeting expectations with steady capacity to grow into broader responsibilities.",
            [
                "Maintain employee engagement and recognition.",
                "Develop additional cross-functional or technical competencies.",
                "Provide progressive career and project opportunities."
            ]),
        new(6, "BOX_6", "Box 6 – High Performer", TalentBands.High, TalentBands.Medium, "#6366f1", "bg-indigo-100 text-indigo-800 border-indigo-200",
            "Consistently exceeds performance expectations and demonstrates readiness for expanded scope.",
            [
                "Assign challenging cross-team or high-impact responsibilities.",
                "Provide advanced professional or technical training.",
                "Explore specialist lead or leadership development pathways."
            ]),
        new(7, "BOX_7", "Box 7 – Untapped Talent", TalentBands.Low, TalentBands.High, "#8b5cf6", "bg-purple-100 text-purple-800 border-purple-200",
            "Demonstrates strong learning agility and future capability, often new in role or facing addressable alignment barriers.",
            [
                "Investigate barriers to current role performance.",
                "Review role suitability, onboarding clarity, and available support.",
                "Provide structured mentoring and targeted capability development."
            ]),
        new(8, "BOX_8", "Box 8 – Emerging Talent", TalentBands.Medium, TalentBands.High, "#14b8a6", "bg-teal-100 text-teal-800 border-teal-200",
            "Solid performer demonstrating high learning agility, adaptability, and strong upward trajectory.",
            [
                "Provide structured stretch assignments.",
                "Assign senior mentors across specialist or leadership tracks.",
                "Develop advanced specialist or leadership capabilities."
            ]),
        new(9, "BOX_9", "Box 9 – Top Talent", TalentBands.High, TalentBands.High, "#10b981", "bg-emerald-100 text-emerald-800 border-emerald-200",
            "Exemplary performer and high-agility catalyst ready for strategic initiatives, senior specialist roles, or succession pools.",
            [
                "Assess succession readiness for critical positions (subject to CSC rules).",
                "Provide executive or advanced specialist professional development.",
                "Assign strategic institutional projects.",
                "Support long-term specialist or leadership career progression."
            ])
    ];

    public static DefaultMatrixBoxDefinition? ResolveBox(string performanceBand, string potentialBand) =>
        MatrixBoxes.FirstOrDefault(b =>
            string.Equals(b.PerformanceBand, performanceBand, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(b.PotentialBand, potentialBand, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<DefaultCriterionDefinition> DefaultPerformanceCriteria { get; } =
    [
        new("PERF_KPI", TalentDimensions.Performance, "KPI and Objective Achievement", 30m,
            "Achievement of agreed role KPIs, service targets, and measurable work objectives.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Misses majority of agreed KPIs without documented external blockers.",
                [2] = "Achieves some targets but misses key milestones or requires frequent intervention.",
                [3] = "Achieves all core KPIs and agreed objectives within expected parameters.",
                [4] = "Exceeds agreed KPIs and delivers measurable value beyond baseline targets.",
                [5] = "Consistently surpasses stretch objectives with verifiable institutional impact."
            }),
        new("PERF_QUALITY", TalentDimensions.Performance, "Quality of Work", 20m,
            "Accuracy, thoroughness, compliance with professional/statutory standards, and low rework rate.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Output frequently contains significant errors or policy non-compliance.",
                [2] = "Requires regular corrections and closer quality review than expected for grade.",
                [3] = "Produces accurate, complete, and policy-compliant work consistently.",
                [4] = "Produces high-precision outputs that raise team quality standards.",
                [5] = "Sets benchmark quality on complex, high-stakes deliverables with zero defects."
            }),
        new("PERF_DELIVERY", TalentDimensions.Performance, "Project and Task Delivery", 20m,
            "Timely execution, prioritisation, and ownership of assigned projects and tasks weighted by complexity.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Repeatedly misses deadlines and fails to communicate delivery risks.",
                [2] = "Delivers routine tasks but struggles with complex or time-sensitive assignments.",
                [3] = "Delivers assigned tasks and project milestones reliably on schedule.",
                [4] = "Proactively drives complex deliverables to completion ahead of schedule.",
                [5] = "Successfully leads critical, high-complexity deliveries under challenging constraints."
            }),
        new("PERF_COMP", TalentDimensions.Performance, "Job Competency", 15m,
            "Proficiency in required technical, professional, and Job Matrix competencies for the assigned grade.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Lacks essential functional knowledge required to operate independently.",
                [2] = "Demonstrates partial proficiency with notable gaps in core job competencies.",
                [3] = "Demonstrates full proficiency across required Job Matrix competencies.",
                [4] = "Applies advanced domain mastery to solve non-routine challenges.",
                [5] = "Recognised subject-matter authority mentoring others on complex competencies."
            }),
        new("PERF_RELIABILITY", TalentDimensions.Performance, "Reliability and Accountability", 10m,
            "Dependability, ownership of outcomes, ethical conduct, and context-aware attendance reliability.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Frequent unexcused reliability issues or lack of ownership for assigned duties.",
                [2] = "Inconsistent follow-through requiring regular reminders.",
                [3] = "Dependable, accountable, and adheres to scheduled commitments and public service ethics.",
                [4] = "Takes full ownership in high-pressure situations and models professional accountability.",
                [5] = "Exemplary institutional dependability trusted with mission-critical responsibilities."
            }),
        new("PERF_TEAM", TalentDimensions.Performance, "Teamwork and Collaboration", 5m,
            "Constructive collaboration across teams, knowledge sharing, and respectful stakeholder service.", true, false,
            new Dictionary<int, string>
            {
                [1] = "Hinders team collaboration or communicates unconstructively.",
                [2] = "Works in silos with limited contribution to shared team outcomes.",
                [3] = "Collaborates constructively, shares information, and supports colleagues.",
                [4] = "Actively bridges teams and strengthens collective morale and productivity.",
                [5] = "Catalyses cross-departmental collaboration and elevates organisational culture."
            })
    ];

    public static IReadOnlyList<DefaultCriterionDefinition> DefaultPotentialCriteria { get; } =
    [
        new("POT_AGILITY", TalentDimensions.Potential, "Learning Agility", 20m,
            "Speed and depth of mastering unfamiliar domains, regulations, technologies, or operational methods.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Resists learning new methods even when supported.",
                [2] = "Requires extended guidance to adapt to unfamiliar tasks.",
                [3] = "Learns and applies new job knowledge effectively within expected timeframes.",
                [4] = "Rapidly absorbs complex new concepts and applies them independently.",
                [5] = "Demonstrates exceptional curiosity and rapid mastery in novel, ambiguous domains."
            }),
        new("POT_PROBLEM", TalentDimensions.Potential, "Problem-Solving and Decision-Making", 20m,
            "Analytical judgement, root-cause reasoning, and sound evidence-based decision-making under complexity.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Struggles to diagnose routine issues without step-by-step direction.",
                [2] = "Handles standard issues but escalates moderately complex problems prematurely.",
                [3] = "Analyses operational problems methodically and makes sound practical decisions.",
                [4] = "Resolves multi-faceted problems using structured evidence and risk awareness.",
                [5] = "Navigates high-ambiguity systemic challenges with strategic clarity and sound judgement."
            }),
        new("POT_CAPACITY", TalentDimensions.Potential, "Capacity for Increased Responsibility", 15m,
            "Demonstrated readiness to handle broader scope, higher complexity, or deeper specialist/leadership breadth.", true, true,
            new Dictionary<int, string>
            {
                [1] = "Currently stretched to capacity by baseline role duties.",
                [2] = "Needs consolidation in current role before taking on broader scope.",
                [3] = "Handles occasional expanded duties reliably within domain.",
                [4] = "Consistently succeeds when given higher-grade or stretch responsibilities.",
                [5] = "Already operates effectively at next-level specialist or leadership complexity."
            }),
        new("POT_ADAPT", TalentDimensions.Potential, "Adaptability to Change", 15m,
            "Constructive resilience when priorities, policies, digital systems, or structures evolve.", true, false,
            new Dictionary<int, string>
            {
                [1] = "Disengages or obstructs necessary operational changes.",
                [2] = "Adapts slowly and requires substantial reassurance during transitions.",
                [3] = "Adjusts constructively to new policies, workflows, and priorities.",
                [4] = "Helps colleagues navigate change while maintaining high delivery.",
                [5] = "Champions institutional modernisation and thrives in dynamic environments."
            }),
        new("POT_INITIATIVE", TalentDimensions.Potential, "Initiative and Innovation", 10m,
            "Proactive identification of service improvements, efficiency gains, and practical innovation.", true, false,
            new Dictionary<int, string>
            {
                [1] = "Acts only when explicitly instructed even on obvious issues.",
                [2] = "Rarely suggests improvements beyond immediate task checklist.",
                [3] = "Identifies and resolves day-to-day workflow inefficiencies.",
                [4] = "Designs and implements practical process or technical improvements.",
                [5] = "Pioneers scalable innovations delivering measurable public-service improvements."
            }),
        new("POT_CAPABILITY", TalentDimensions.Potential, "Leadership or Specialist Capability", 10m,
            "Demonstrated excellence in either guiding people/projects OR advancing deep technical/professional mastery (non-managerial specialists are rated equally on specialist impact).", true, true,
            new Dictionary<int, string>
            {
                [1] = "Shows neither coaching influence nor emerging specialist depth.",
                [2] = "Limited influence on peers or specialist practice.",
                [3] = "Demonstrates solid peer guidance or dependable specialist competence.",
                [4] = "Trusted team coordinator OR go-to advanced technical/professional specialist.",
                [5] = "Inspiring institutional leader OR distinguished principal domain specialist."
            }),
        new("POT_DEV_APP", TalentDimensions.Potential, "Application of Professional Development", 10m,
            "Translating training, feedback, certifications, and mentoring into observable workplace improvement.", true, false,
            new Dictionary<int, string>
            {
                [1] = "Does not apply feedback or completed training to daily work.",
                [2] = "Applies training inconsistently without sustained behavioural change.",
                [3] = "Applies learning and supervisor feedback to improve job execution.",
                [4] = "Actively seeks development and translates it into higher team capability.",
                [5] = "Systematically converts learning into institutional best practices and peer training."
            })
    ];

    public static IReadOnlyList<(string PresetKey, string Name, string TargetCategory, IReadOnlyList<(string Code, string Name, decimal Weight, string Description)> PerformanceCriteria)> RoleSpecificFrameworkPresets { get; } =
    [
        ("SOFTWARE_DEV", "Software Engineering & Digital Systems Framework", "Information Technology",
        [
            ("DEV_QUALITY", "Software Quality, Security & Architecture", 30m, "Code quality, defect prevention, secure engineering practices, and maintainable design."),
            ("DEV_DELIVERY", "Sprint & System Delivery", 25m, "Reliable delivery of weighted engineering tasks, releases, and technical milestones."),
            ("DEV_PROBLEM", "Technical Problem-Solving & Diagnostics", 20m, "Root-cause debugging, incident resolution, and performance optimisation."),
            ("DEV_COMP", "Engineering & Stack Competencies", 15m, "Mastery of required languages, databases, DevOps, and platform standards."),
            ("DEV_COLLAB", "Code Review, Reliability & Collaboration", 10m, "Constructive code reviews, documentation, operational reliability, and team support.")
        ]),
        ("TEACHER_EDU", "Education & Teaching Professionals Framework", "Education",
        [
            ("EDU_TEACHING", "Instructional & Pedagogical Quality", 30m, "Lesson planning, inclusive classroom delivery, and curriculum alignment."),
            ("EDU_OUTCOMES", "Student Learning Progress & Engagement", 25m, "Documented student progression, formative assessment feedback, and learner support."),
            ("EDU_PROFDEV", "Curriculum & Professional Practice", 20m, "Subject mastery, pedagogical innovation, and continuous professional development."),
            ("EDU_SAFE", "Pastoral Care, Reliability & Safeguarding", 15m, "Student welfare, professional reliability, and adherence to school standards."),
            ("EDU_COMMUNITY", "Collegial & Parent Collaboration", 10m, "Constructive engagement with educators, leadership, and parents/guardians.")
        ]),
        ("HEALTHCARE_CLINICAL", "Healthcare & Clinical Services Framework", "Healthcare",
        [
            ("MED_CLINICAL", "Clinical Competency & Patient Safety", 35m, "Adherence to clinical protocols, diagnostic/care accuracy, and patient safety standards."),
            ("MED_SERVICE", "Care Quality & Continuity", 25m, "Compassionate patient care, accurate clinical documentation, and timely intervention."),
            ("MED_STANDARDS", "Licensing, Ethics & Infection Control", 20m, "Compliance with statutory licensing, medical ethics, and regulatory standards."),
            ("MED_RELIABILITY", "Shift Reliability & Emergency Readiness", 10m, "Dependable clinical handover and readiness within scheduled duties."),
            ("MED_MULTIDISC", "Multidisciplinary Team Collaboration", 10m, "Clear communication and coordination across medical, nursing, and allied units.")
        ]),
        ("ADMIN_CIVIL", "Administrative & Public Service Delivery Framework", "Administration",
        [
            ("ADM_ACCURACY", "Record Accuracy & Regulatory Compliance", 30m, "Precision in official correspondence, filings, procurement/finance rules, andCSC procedures."),
            ("ADM_EFFICIENCY", "Case & Workflow Processing Efficiency", 25m, "Timely turnaround of citizen/internal requests within SLA targets."),
            ("ADM_SERVICE", "Public & Internal Service Quality", 20m, "Professional, transparent, and responsive service to citizens and agencies."),
            ("ADM_RELIABILITY", "Reliability & Custody Accountability", 15m, "Dependable execution, confidentiality stewardship, and attendance accountability."),
            ("ADM_TEAM", "Inter-Unit Coordination", 10m, "Smooth coordination across sections, registries, and departments.")
        ]),
        ("MANAGER_LEAD", "Management & Departmental Leadership Framework", "Management",
        [
            ("MGR_OUTCOMES", "Unit KPI & Strategic Plan Delivery", 30m, "Achievement of departmental mandates, operational targets, and service SLAs."),
            ("MGR_PEOPLE", "People Leadership, Coaching & Fair Evaluation", 25m, "Timely coaching, objective staff development, and healthy team retention/engagement."),
            ("MGR_RESOURCE", "Planning, Budget & Resource Governance", 20m, "Prudent workload allocation, fiscal/budget compliance, and risk management."),
            ("MGR_DECISION", "Governance, Accountability & Decision Quality", 15m, "Timely, transparent, policy-compliant managerial decisions."),
            ("MGR_CROSS", "Cross-Agency & Executive Alignment", 10m, "Constructive collaboration across divisions, ministries, and stakeholders.")
        ]),
        ("TECH_SPECIALIST", "Technical & Policy Specialist Framework", "Technical Specialist",
        [
            ("SPC_EXPERTISE", "Domain & Technical Advisory Depth", 30m, "Authoritative technical analysis, policy/engineering rigour, and standards compliance."),
            ("SPC_RESOLUTION", "Complex Problem & Escalation Resolution", 25m, "Resolution of high-complexity technical, legal, or operational escalations."),
            ("SPC_INNOVATION", "Methodology & Process Innovation", 20m, "Modernisation of tools, technical standards, and institutional capability."),
            ("SPC_DELIVERY", "Specialist Deliverable Quality & Timeliness", 15m, "On-time, publication-grade technical reports, designs, and audits."),
            ("SPC_MENTOR", "Knowledge Transfer & Peer Enablement", 10m, "Documentation, technical mentoring, and institutional knowledge continuity.")
        ])
    ];
}
