/** @type {import('tailwindcss').Config} */
module.exports = {
    darkMode: ['selector', '[data-theme="dark"], .dark'],
    content: [
        "./HRM.UI/Components/**/*.{razor,cs}",
        "./HRM.UI/Helpers/**/*.cs",
        "./HRM.UserGuide/**/*.{razor,cs}",
        "./HRM.Api/Views/**/*.cshtml",
    ],
    theme: {
        extend: {
            fontFamily: {
                sans: ['Inter', 'ui-sans-serif', 'system-ui', '-apple-system', 'BlinkMacSystemFont', 'Segoe UI', 'Roboto', 'Arial', 'sans-serif'],
                dhivehi: ['MV Waheed', 'Faruma', 'Noto Sans Thaana', 'Inter', 'sans-serif'],
            },
            colors: {
                // PeopleAxis Enterprise Brand & Semantic Tokens
                brand: {
                    navy: 'var(--pa-brand-navy, #101D36)',
                    primary: 'var(--pa-primary, #2563EB)',
                    hover: 'var(--pa-primary-hover, #1D4ED8)',
                    accent: 'var(--pa-accent, #60A5FA)',
                    teal: 'var(--pa-secondary, #0D9488)',
                    light: 'var(--pa-light-blue, #DBEAFE)',
                },
                surface: {
                    page: 'var(--app-page-bg, #F8FAFC)',
                    card: 'var(--app-surface-bg, #FFFFFF)',
                    secondary: 'var(--pa-surface-secondary, #F1F5F9)',
                    elevated: 'var(--app-elevated-bg, #FFFFFF)',
                },
                semantic: {
                    success: 'var(--pa-success, #16A34A)',
                    warning: 'var(--pa-warning, #D97706)',
                    error: 'var(--pa-error, #DC2626)',
                    info: 'var(--pa-info, #0284C7)',
                    neutral: 'var(--pa-neutral, #64748B)',
                },
                // Corporate Blue Theme
                primary: {
                    50: '#eff6ff',
                    100: '#dbeafe',
                    200: '#bfdbfe',
                    300: '#93c5fd',
                    400: '#60a5fa',
                    500: '#3b82f6', // Main Brand Color
                    600: '#2563eb', // Hover states
                    700: '#1d4ed8',
                    800: '#1e40af', // Sidebar Background
                    900: '#1e3a8a',
                    950: '#172554',
                },
                slate: {
                    50: '#f8fafc', // App Background
                    100: '#f1f5f9', // Card Borders
                    // ... default slate colors will handle text and accents
                }
            },
            boxShadow: {
                'card': '0 1px 3px 0 rgba(15, 23, 42, 0.06), 0 1px 2px -1px rgba(15, 23, 42, 0.04)', 'panel': '0 4px 12px -2px rgba(15, 23, 42, 0.06), 0 2px 4px -2px rgba(15, 23, 42, 0.04)',
                'card-hover': '0 10px 15px -3px rgba(0, 0, 0, 0.08), 0 4px 6px -2px rgba(0, 0, 0, 0.04)',
            },
            backgroundImage: {
                'gradient-radial': 'radial-gradient(var(--tw-gradient-stops))',
                'profile-card': 'linear-gradient(to right bottom, #3b82f6, #1d4ed8)',
            }
        },
    },
    // Match the previous browser runtime's default form styling.
    plugins: [],
}
