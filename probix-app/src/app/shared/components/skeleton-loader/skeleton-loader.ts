import { Component } from '@angular/core';
import { Skeleton } from 'primeng/skeleton';

@Component({
    selector: 'app-skeleton-loader',
    imports: [Skeleton],
    templateUrl: './skeleton-loader.html',
    styleUrl: './skeleton-loader.scss'
})
export class SkeletonLoader {}
