/*
 * Se incluye (-include) al compilar libswe para el oráculo, sin tocar su código. Swiss Ephemeris C 2.10.03 reserva el
 * búfer de coeficientes de un cuerpo con el tamaño del primer fichero .se1 que lee y no lo amplía al pasar a otro con más
 * coeficientes (sepl_18 → sepl_12): escribe fuera de la reserva y el proceso termina abortando. Con holgura en cada
 * reserva ese desbordamiento cae en memoria propia y el resultado es el correcto.
 */
#include <stdlib.h>
#include <string.h>
#define malloc(n) malloc((size_t)(n) + 8192)
#define calloc(n, s) calloc(1, (size_t)(n) * (s) + 8192)
