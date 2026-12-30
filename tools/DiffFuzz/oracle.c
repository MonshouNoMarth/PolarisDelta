/*
 * Oráculo de las pruebas diferenciales: responde consultas con Swiss Ephemeris C 2.10.03 (libswe oficial).
 * No comparte código con PolarisDelta ni con SwissEphNet. Lo compila y ejecuta tools/DiffFuzz/run.sh.
 *
 * Entrada (stdin): una consulta por línea, «op args…», números en decimal. Salida: una línea por consulta, «ok v1 v2 …»
 * o «err». Los signos de operación están documentados junto a cada case.
 */
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "swephexp.h"

#define DEG (M_PI / 180.0)
#define BLOCK18 2378496.5 /* 1800-01-01: cambio de sepl_12 a sepl_18 */
#define MAXARGS 40

static const char *ephe;
static int block = -99;

static void reopen(void)
{
    swe_close();
    swe_set_ephe_path((char *)ephe);
    /* DE441, la que la propia biblioteca toma de la cabecera de los .se1; fijarla evita que dependa de la 1.ª llamada. */
    swe_set_tid_acc(SE_TIDAL_DE441);
}

/* Cada bloque de 600 años se consulta con la biblioteca recién abierta (y siempre, a menos de 2 días del borde, y en la
 * consulta siguiente a una de esas: puede haber leído los dos ficheros, y con los dos leídos C desplaza las posiciones;
 * medido, 0,63" y 6E-5 ua en Plutón 27 días después de 1800 tras pedir Eris a 6 horas del cambio). */
static void prepare(double jd)
{
    static int dirty = 0;
    int b = jd < BLOCK18 ? 0 : 1, near = fabs(jd - BLOCK18) < 2;
    if (b != block || near || dirty) reopen();
    dirty = near;
    block = b;
}

static double wrap(double d)
{
    d = fmod(d, 360.0);
    if (d < 0) d += 360.0;
    return d > 180.0 ? d - 360.0 : d;
}

static int calc(double jd, int ipl, int flags, double *xx)
{
    char serr[AS_MAXCH];
    int ret = swe_calc_ut(jd, ipl, SEFLG_SWIEPH | SEFLG_SPEED | flags, xx, serr);
    if (ret < 0) return 0;
    /* Una caída a Moshier no vale como referencia (los puntos medios son analíticos). */
    return (ret & SEFLG_SWIEPH) || ipl == SE_MEAN_NODE || ipl == SE_MEAN_APOG;
}

/* sid < 0: tropical; si no, ayanamsa SE_SIDM_*. */
static int zodiac(int sid)
{
    if (sid < 0) return 0;
    swe_set_sid_mode(sid, 0, 0);
    return SEFLG_SIDEREAL;
}

typedef struct { double t, phase, rate, la, lb; } Phase;

static Phase phase_at(double t, int a, int b, double fixed, int sid)
{
    Phase p;
    double xa[6], xb[6] = {0};
    int f = zodiac(sid);
    prepare(t);
    if (!calc(t, a, f, xa)) exit(3);
    if (b >= 0) { if (!calc(t, b, f, xb)) exit(3); }
    else xb[0] = fixed;
    p.t = t; p.la = xa[0]; p.lb = xb[0]; p.phase = xa[0] - xb[0]; p.rate = xa[3] - xb[3];
    return p;
}

/* Barrido por fuerza bruta: raíces de la fase y estaciones sin cruce dentro del orbe. */
static void cycle(double *v, int n)
{
    int a = (int)v[0], b = (int)v[1], sid = (int)v[3], nang = (int)v[8];
    double fixed = v[2], start = v[4], end = v[5], step = v[6], orb = v[7];
    (void)n;
    printf("ok");
    Phase p = phase_at(start, a, b, fixed, sid);
    while (p.t < end) {
        Phase q = phase_at(fmin(p.t + step, end), a, b, fixed, sid);
        Phase cut[3];
        int nc = 0, has_ext = 0;
        cut[nc++] = p;
        if ((p.rate < 0) != (q.rate < 0)) { /* extremo de la fase dentro del paso */
            Phase lo = p, hi = q;
            for (int i = 0; i < 50 && hi.t - lo.t > 1e-9; i++) {
                Phase m = phase_at(0.5 * (lo.t + hi.t), a, b, fixed, sid);
                if ((m.rate < 0) == (lo.rate < 0)) lo = m; else hi = m;
            }
            cut[nc++] = hi; has_ext = 1;
        }
        cut[nc++] = q;
        for (int k = 0; k < nang; k++) {
            double ang = v[9 + k];
            for (int c = 0; c + 1 < nc; c++) {
                double g0 = wrap(cut[c].phase - ang), g1 = wrap(cut[c + 1].phase - ang);
                if (fabs(g0) > 60 || fabs(g1) > 60) continue;
                if (!((g0 < 0 && g1 >= 0) || (g0 > 0 && g1 <= 0))) continue;
                Phase lo = cut[c], hi = cut[c + 1];
                for (int i = 0; i < 60 && hi.t - lo.t > 1e-10; i++) {
                    Phase m = phase_at(0.5 * (lo.t + hi.t), a, b, fixed, sid);
                    if ((wrap(m.phase - ang) < 0) == (g0 < 0)) lo = m; else hi = m;
                }
                printf(" X %.17g %.17g %.17g 0", hi.t, ang, hi.rate);
            }
            if (has_ext && orb > 0) {
                double g = wrap(cut[1].phase - ang);
                int minimum = p.rate < 0;
                if (fabs(g) <= orb && (minimum ? g > 0 : g < 0)) printf(" S %.17g %.17g 0 %.17g", cut[1].t, ang, g);
            }
        }
        p = q;
    }
    printf("\n");
}

int main(int argc, char **argv)
{
    static char line[4096];
    if (argc < 2) { fprintf(stderr, "uso: oracle carpeta_ephe < consultas\n"); return 2; }
    ephe = argv[1];
    if (argc > 2) { char s[256]; printf("%s\n", swe_version(s)); return 0; }
    reopen();
    while (fgets(line, sizeof line, stdin)) {
        char *save = NULL, *tok = strtok_r(line, " \n", &save), op, word[64] = "", serr[AS_MAXCH];
        double v[MAXARGS] = {0}, xx[6], eq[6];
        int n = 0;
        if (!tok) continue;
        op = tok[0];
        while ((tok = strtok_r(NULL, " \n", &save)) && n < MAXARGS) {
            if (tok[0] == '@') { strncpy(word, tok + 1, sizeof word - 1); continue; }
            v[n++] = strtod(tok, NULL);
        }
        switch (op) {
        case 'P': { /* jd cuerpo sid topo lat lon alt → lon lat dist vel AR dec */
            prepare(v[0]);
            int topo = v[3] != 0 ? SEFLG_TOPOCTR : 0;
            if (topo) swe_set_topo(v[5], v[4], v[6]);
            int f = zodiac((int)v[2]);
            if (!calc(v[0], (int)v[1], f | topo, xx) || !calc(v[0], (int)v[1], topo | SEFLG_EQUATORIAL, eq)) { puts("err"); break; }
            printf("ok %.17g %.17g %.17g %.17g %.17g %.17g\n", xx[0], xx[1], xx[2], xx[3], eq[0], eq[1]);
            break;
        }
        case 'H': { /* jd sid lat lon letra → 12 cúspides, ASC, MC, ARMC, vértice */
            double cusps[37], ascmc[10]; /* 37: el sistema de sectores (G) */
            prepare(v[0]);
            int f = zodiac((int)v[1]);
            if (swe_houses_ex(v[0], f, v[2], v[3], word[0], cusps, ascmc) < 0) { puts("err"); break; }
            /* Signos enteros en J2000: C redondea antes de proyectar y sus cúspides no caen en comienzos de signo. La definición
             * del sistema es el signo del ASC, que sí es de C. Única excepción a «la referencia es C». */
            if (word[0] == 'W' && (int)v[1] == SE_SIDM_J2000)
                for (int i = 1; i <= 12; i++) cusps[i] = fmod(30 * floor(ascmc[0] / 30) + 30 * (i - 1), 360);
            printf("ok");
            for (int i = 1; i <= 12; i++) printf(" %.17g", cusps[i]);
            printf(" %.17g %.17g %.17g %.17g\n", ascmc[0], ascmc[1], ascmc[2], ascmc[3]);
            break;
        }
        case 'F': { /* jd sid @designación → lon lat dec */
            char star[AS_MAXCH];
            prepare(v[0]);
            int f = zodiac((int)v[1]);
            snprintf(star, sizeof star, "%s", word);
            if (swe_fixstar2_ut(star, v[0], SEFLG_SWIEPH | f, xx, serr) < 0) { puts("err"); break; }
            snprintf(star, sizeof star, "%s", word);
            if (swe_fixstar2_ut(star, v[0], SEFLG_SWIEPH | SEFLG_EQUATORIAL, eq, serr) < 0) { puts("err"); break; }
            printf("ok %.17g %.17g %.17g\n", xx[0], xx[1], eq[1]);
            break;
        }
        case 'U': { /* año mes día hora min seg → JD UT1 */
            double d[2];
            prepare(swe_julday((int)v[0], (int)v[1], (int)v[2], 12, SE_GREG_CAL));
            if (swe_utc_to_jd((int)v[0], (int)v[1], (int)v[2], (int)v[3], (int)v[4], v[5], SE_GREG_CAL, d, serr) < 0) { puts("err"); break; }
            printf("ok %.17g\n", d[1]);
            break;
        }
        case 'J': /* año mes día hora → JD gregoriano y juliano */
            printf("ok %.17g %.17g\n", swe_julday((int)v[0], (int)v[1], (int)v[2], v[3], SE_GREG_CAL),
                swe_julday((int)v[0], (int)v[1], (int)v[2], v[3], SE_JUL_CAL));
            break;
        case 'G': { /* jd → año mes día segundos del día (gregoriano) */
            int y, m, d; double h;
            swe_revjul(v[0], SE_GREG_CAL, &y, &m, &d, &h);
            printf("ok %d %d %d %.17g\n", y, m, d, h * 3600);
            break;
        }
        case 'A': { /* jd sid → ayanamsa */
            double a;
            prepare(v[0]);
            zodiac((int)v[1]);
            if (swe_get_ayanamsa_ex_ut(v[0], SEFLG_SWIEPH, &a, serr) < 0) { puts("err"); break; }
            printf("ok %.17g\n", a);
            break;
        }
        case 'T': /* jd → tiempo sidéreo aparente de Greenwich (grados) */
            prepare(v[0]);
            printf("ok %.17g\n", swe_sidtime(v[0]) * 15);
            break;
        case 'Z': { /* jd cuerpo lat lon → acimut desde el norte, altura verdadera (geocéntrica) */
            double geo[3] = {v[3], v[2], 0}, az[3];
            prepare(v[0]);
            if (!calc(v[0], (int)v[1], 0, xx)) { puts("err"); break; }
            swe_azalt(v[0], SE_ECL2HOR, geo, 0, 0, xx, az);
            printf("ok %.17g %.17g\n", fmod(az[0] + 180, 360), az[1]);
            break;
        }
        case 'E': { /* jd solar(1)/lunar(0) → tipo tret[10] magnitud penumbral saros miembro lat lon */
            double tret[10] = {0}, attr[20] = {0}, geo[10] = {0};
            int ret, w;
            /* Una búsqueda que llega a 1800 se repite desde el 2 de enero con la biblioteca limpia. */
            for (int pass = 0; pass < 2; pass++) {
                double from = pass ? BLOCK18 + 1 : v[0];
                reopen(); block = from < BLOCK18 ? 0 : 1;
                ret = v[1] ? swe_sol_eclipse_when_glob(from, SEFLG_SWIEPH, 0, tret, 0, serr)
                           : swe_lun_eclipse_when(from, SEFLG_SWIEPH, 0, tret, 0, serr);
                if (ret < 0 || v[0] >= BLOCK18 || tret[0] < BLOCK18 - 1) break;
            }
            if (ret < 0) { puts("err"); break; }
            reopen(); block = tret[0] < BLOCK18 ? 0 : 1;
            w = v[1] ? swe_sol_eclipse_where(tret[0], SEFLG_SWIEPH, geo, attr, serr)
                     : swe_lun_eclipse_how(tret[0], SEFLG_SWIEPH, geo, attr, serr);
            if (w < 0) { puts("err"); break; }
            printf("ok %d", ret);
            for (int i = 0; i < 10; i++) printf(" %.17g", tret[i]);
            printf(" %.17g %.17g %.17g %.17g %.17g %.17g\n", attr[0], attr[1], attr[9], attr[10], geo[1], geo[0]);
            break;
        }
        case 'W': { /* jd → central lat lon (línea central de un eclipse solar) */
            double geo[10] = {0}, attr[20] = {0};
            prepare(v[0]);
            int ret = swe_sol_eclipse_where(v[0], SEFLG_SWIEPH, geo, attr, serr);
            printf("ok %d %.17g %.17g\n", ret > 0 && (ret & SE_ECL_CENTRAL) ? 1 : 0, geo[1], geo[0]);
            break;
        }
        case 'C': /* a b(-1=fijo) lon_fija sid inicio fin paso orbe n ángulos… → X t áng vel 0 | S t áng 0 desvío */
            cycle(v, n);
            break;
        case 'R': { /* cuerpo(0 Sol, 1 Luna) lon sid inicio lat lon → t del siguiente paso por lon (swe_solcross_ut / swe_mooncross_ut), lon en t, ASC, MC */
            double cusps[13], ascmc[10], t;
            prepare(v[3]);
            int f = zodiac((int)v[2]);
            t = (int)v[0] == SE_MOON ? swe_mooncross_ut(v[1], v[3], SEFLG_SWIEPH | f, serr)
                                     : swe_solcross_ut(v[1], v[3], SEFLG_SWIEPH | f, serr);
            if (t < v[3]) { puts("err"); break; }
            /* swe_*cross_ut se detiene a 0,001" y, si la búsqueda empezó en el otro fichero, C deja los dos leídos y el Sol se
             * desplaza 0,003" (0,07 s de instante): se afina con la biblioteca abierta en el bloque del resultado. */
            prepare(t);
            f = zodiac((int)v[2]);
            for (int i = 0; i < 6; i++) {
                if (!calc(t, (int)v[0], f, xx)) break;
                double d = wrap(xx[0] - v[1]);
                if (fabs(d) < 1e-10) break;
                t -= d / xx[3];
            }
            if (!calc(t, (int)v[0], f, xx) || swe_houses_ex(t, f, v[4], v[5], 'E', cusps, ascmc) < 0) { puts("err"); break; }
            printf("ok %.17g %.17g %.17g %.17g\n", t, xx[0], ascmc[0], ascmc[1]);
            break;
        }
        case 'S': { /* jd_natal jd_real sid lat lon @casas → progresión secundaria: día progresado, Sol, Luna, ASC, MC y cúspides
                     * (MC natal + arco solar; casas con swe_houses_armc y la oblicuidad verdadera del día progresado) */
            double cusps[37], ascmc[10], sun0[6], moon[6], ecl[6], ayan = 0, mc0;
            prepare(v[0]);
            int f = zodiac((int)v[2]);
            if (!calc(v[0], SE_SUN, f, sun0) || swe_houses_ex(v[0], f, v[3], v[4], 'E', cusps, ascmc) < 0) { puts("err"); break; }
            mc0 = ascmc[1];
            double t = v[0] + (v[1] - v[0]) / 365.24219;
            prepare(t);
            f = zodiac((int)v[2]);
            if (!calc(t, SE_SUN, f, xx) || !calc(t, SE_MOON, f, moon)) { puts("err"); break; }
            if (swe_calc_ut(t, SE_ECL_NUT, 0, ecl, serr) < 0) { puts("err"); break; }
            if (f && swe_get_ayanamsa_ex_ut(t, SEFLG_SWIEPH | f, &ayan, serr) < 0) { puts("err"); break; }
            double mc = fmod(mc0 + xx[0] - sun0[0] + 720, 360);
            double l = (mc + ayan) * DEG, e = ecl[0] * DEG;
            double armc = fmod(atan2(sin(l) * cos(e), cos(l)) / DEG + 360, 360);
            /* En el círculo polar C devuelve ERR con Porfirio en las cúspides (como swe_houses_ex): también es la referencia. */
            swe_houses_armc(armc, v[3], ecl[0], word[0], cusps, ascmc);
            double asc = fmod(ascmc[0] - ayan + 360, 360);
            printf("ok %.17g %.17g %.17g %.17g %.17g", t, xx[0], moon[0], asc, fmod(ascmc[1] - ayan + 360, 360));
            for (int i = 1; i <= 12; i++)
                printf(" %.17g", word[0] == 'W' ? fmod(30 * floor(asc / 30) + 30 * (i - 1), 360) : fmod(cusps[i] - ayan + 360, 360));
            putchar('\n');
            break;
        }
        case 'Q': { /* lonA velA lonB velB → separación y velocidad de la separación, con vectores unitarios */
            double a0 = v[0] * DEG, b0 = v[2] * DEG, h = 1e-4;
            double s0 = atan2(fabs(sin(b0 - a0)), cos(b0 - a0)) / DEG;
            double a1 = (v[0] + h * v[1]) * DEG, b1 = (v[2] + h * v[3]) * DEG;
            double s1 = atan2(fabs(sin(b1 - a1)), cos(b1 - a1)) / DEG;
            printf("ok %.17g %.17g\n", s0, (s1 - s0) / h);
            break;
        }
        default:
            puts("err");
        }
    }
    swe_close();
    return 0;
}
