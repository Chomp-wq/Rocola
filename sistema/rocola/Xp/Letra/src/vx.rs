// Vectores AVX de 4 u 8 numeros. Sin AVX2: lo entero va en 128 bits (AVX). Con FMA si el programa se compila con +fma.
// En Piledriver guardar 256 bits de golpe es lentisimo: se guarda en dos mitades de 128.
use std::arch::x86_64::*;
pub trait Vx: Copy {
    const W: usize;
    unsafe fn set(x: f32) -> Self;
    unsafe fn ld(p: *const f32) -> Self;
    unsafe fn st(self, p: *mut f32);
    /// W enteros de 8 bits, en flotante
    unsafe fn ld8(p: *const i8) -> Self;
    unsafe fn add(self, b: Self) -> Self;
    unsafe fn sub(self, b: Self) -> Self;
    unsafe fn mul(self, b: Self) -> Self;
    unsafe fn div(self, b: Self) -> Self;
    unsafe fn max(self, b: Self) -> Self;
    unsafe fn min(self, b: Self) -> Self;
    unsafe fn sqrt(self) -> Self;
    unsafe fn abs(self) -> Self;
    unsafe fn copysign(self, s: Self) -> Self;
    unsafe fn round(self) -> Self;
    unsafe fn pow2(self) -> Self; // 2^n con n entero en flotante
    /// self + a*b
    unsafe fn fma(self, a: Self, b: Self) -> Self;
}
#[inline(always)]
unsafe fn p2i(n: __m128) -> __m128 {
    _mm_castsi128_ps(_mm_add_epi32(_mm_slli_epi32::<23>(_mm_cvtps_epi32(n)), _mm_set1_epi32(127 << 23)))
}
#[derive(Clone, Copy)]
pub struct F4(pub __m128);
#[derive(Clone, Copy)]
pub struct F8(pub __m256);
macro_rules! comun {
    ($t:ident, $set1:ident, $ld:ident, $add:ident, $sub:ident, $mul:ident, $div:ident, $max:ident, $min:ident, $sqrt:ident, $and:ident, $andnot:ident, $or:ident) => {
        #[inline(always)] unsafe fn set(x: f32) -> Self { $t($set1(x)) }
        #[inline(always)] unsafe fn ld(p: *const f32) -> Self { $t($ld(p)) }
        #[inline(always)] unsafe fn add(self, b: Self) -> Self { $t($add(self.0, b.0)) }
        #[inline(always)] unsafe fn sub(self, b: Self) -> Self { $t($sub(self.0, b.0)) }
        #[inline(always)] unsafe fn mul(self, b: Self) -> Self { $t($mul(self.0, b.0)) }
        #[inline(always)] unsafe fn div(self, b: Self) -> Self { $t($div(self.0, b.0)) }
        #[inline(always)] unsafe fn max(self, b: Self) -> Self { $t($max(self.0, b.0)) }
        #[inline(always)] unsafe fn min(self, b: Self) -> Self { $t($min(self.0, b.0)) }
        #[inline(always)] unsafe fn sqrt(self) -> Self { $t($sqrt(self.0)) }
        #[inline(always)] unsafe fn abs(self) -> Self { $t($andnot($set1(-0.0), self.0)) }
        #[inline(always)] unsafe fn copysign(self, s: Self) -> Self { $t($or($andnot($set1(-0.0), self.0), $and($set1(-0.0), s.0))) }
    };
}
impl Vx for F4 {
    const W: usize = 4;
    #[inline(always)] unsafe fn ld8(p: *const i8) -> Self { F4(_mm_cvtepi32_ps(_mm_cvtepi8_epi32(_mm_loadu_si32(p as *const _)))) }
    comun!(F4, _mm_set1_ps, _mm_loadu_ps, _mm_add_ps, _mm_sub_ps, _mm_mul_ps, _mm_div_ps, _mm_max_ps, _mm_min_ps, _mm_sqrt_ps, _mm_and_ps, _mm_andnot_ps, _mm_or_ps);
    #[inline(always)] unsafe fn st(self, p: *mut f32) { _mm_storeu_ps(p, self.0) }
    #[inline(always)] unsafe fn round(self) -> Self { F4(_mm_round_ps::<8>(self.0)) }
    #[inline(always)] unsafe fn pow2(self) -> Self { F4(p2i(self.0)) }
    #[inline(always)] unsafe fn fma(self, a: Self, b: Self) -> Self {
        #[cfg(target_feature = "fma")] { F4(_mm_fmadd_ps(a.0, b.0, self.0)) }
        #[cfg(not(target_feature = "fma"))] { F4(_mm_add_ps(self.0, _mm_mul_ps(a.0, b.0))) }
    }
}
impl Vx for F8 {
    const W: usize = 8;
    #[inline(always)] unsafe fn ld8(p: *const i8) -> Self { F8(_mm256_cvtepi32_ps(_mm256_insertf128_si256::<1>(_mm256_castsi128_si256(_mm_cvtepi8_epi32(_mm_loadu_si32(p as *const _))), _mm_cvtepi8_epi32(_mm_loadu_si32(p.add(4) as *const _))))) }
    comun!(F8, _mm256_set1_ps, _mm256_loadu_ps, _mm256_add_ps, _mm256_sub_ps, _mm256_mul_ps, _mm256_div_ps, _mm256_max_ps, _mm256_min_ps, _mm256_sqrt_ps, _mm256_and_ps, _mm256_andnot_ps, _mm256_or_ps);
    #[inline(always)] unsafe fn st(self, p: *mut f32) {
        _mm_storeu_ps(p, _mm256_castps256_ps128(self.0));
        _mm_storeu_ps(p.add(4), _mm256_extractf128_ps::<1>(self.0));
    }
    #[inline(always)] unsafe fn round(self) -> Self { F8(_mm256_round_ps::<8>(self.0)) }
    #[inline(always)] unsafe fn pow2(self) -> Self {
        let a = p2i(_mm256_castps256_ps128(self.0));
        let b = p2i(_mm256_extractf128_ps::<1>(self.0));
        F8(_mm256_insertf128_ps::<1>(_mm256_castps128_ps256(a), b))
    }
    #[inline(always)] unsafe fn fma(self, a: Self, b: Self) -> Self {
        #[cfg(target_feature = "fma")] { F8(_mm256_fmadd_ps(a.0, b.0, self.0)) }
        #[cfg(not(target_feature = "fma"))] { F8(_mm256_add_ps(self.0, _mm256_mul_ps(a.0, b.0))) }
    }
}
#[inline(always)]
pub unsafe fn exp<V: Vx>(x: V) -> V {
    let x = x.max(V::set(-87.0)).min(V::set(87.0));
    let n = x.mul(V::set(std::f32::consts::LOG2_E)).round();
    let r = x.fma(n, V::set(-0.693359375)).fma(n, V::set(2.12194440e-4));
    let mut p = V::set(1.0 / 720.0);
    for c in [1.0 / 120.0, 1.0 / 24.0, 1.0 / 6.0, 0.5, 1.0, 1.0] { p = V::set(c).fma(p, r); }
    p.mul(n.pow2())
}
#[inline(always)]
pub unsafe fn sig<V: Vx>(x: V) -> V { V::set(1.0).div(V::set(1.0).add(exp(V::set(0.0).sub(x)))) }
#[inline(always)]
pub unsafe fn tanh<V: Vx>(x: V) -> V { V::set(1.0).sub(V::set(2.0).div(exp(x.add(x)).add(V::set(1.0)))) }
#[inline(always)]
pub unsafe fn gelu<V: Vx>(x: V) -> V {
    let z = x.mul(V::set(std::f32::consts::FRAC_1_SQRT_2));
    let a = z.abs();
    let t = V::set(1.0).div(V::set(1.0).fma(V::set(0.3275911), a));
    let mut p = V::set(1.061405429);
    for c in [-1.453152027, 1.421413741, -0.284496736, 0.254829592] { p = V::set(c).fma(p, t); }
    let e = V::set(1.0).sub(p.mul(t).mul(exp(V::set(0.0).sub(a.mul(a))))).copysign(z);
    x.mul(V::set(0.5)).mul(V::set(1.0).add(e))
}
